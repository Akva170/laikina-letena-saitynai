using System.Security.Cryptography;
using System.Text;
using LaikinaLetena.Api.Contracts;
using LaikinaLetena.Api.Data;
using LaikinaLetena.Api.Infrastructure;
using LaikinaLetena.Api.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace LaikinaLetena.Api.Services;

// Optional TOTP second factor: setup → enable with a first code → login needs a code (or a single-use recovery code).
public sealed class TwoFactorService(ShelterDbContext db, IDataProtectionProvider protection)
{
    public const string Issuer = "Laikina letena";
    public const int MaxFailures = 5;
    public static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(5);
    public const int RecoveryCodeCount = 10;
    private const string RecoveryAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ234567";

    private readonly IDataProtector protector = protection.CreateProtector("LaikinaLetena.TwoFactor.Secret.v1");

    public async Task<TwoFactorSetupResponse> SetupAsync(long actorId, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var actor = await RowLocks.ActorAsync(db, actorId, ct);
        if (actor.TwoFactorEnabled) { throw ApiException.Conflict("2FA jau įjungtas. Norint pakeisti programėlę, pirmiausia 2FA išjungti."); }
        // A repeated setup replaces the pending secret; the old QR code stops working before it was ever enabled.
        var secret = Totp.NewSecret();
        actor.TwoFactorPendingSecret = protector.Protect(Convert.ToBase64String(secret));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return new(Totp.ToBase32(secret), Totp.OtpauthUri(Issuer, actor.Email, secret), Totp.Algorithm, Totp.Digits, Totp.PeriodSeconds);
    }

    public async Task<RecoveryCodesResponse> EnableAsync(long actorId, Guid currentSession, TwoFactorCodeRequest input, CancellationToken ct)
    {
        RequestBodies.Validate(input);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var actor = await RowLocks.ActorAsync(db, actorId, ct);
        if (actor.TwoFactorEnabled) { throw ApiException.Conflict("2FA jau įjungtas."); }
        if (actor.TwoFactorPendingSecret is null) { throw ApiException.Conflict("Pirmiausia vykdyti POST /api/auth/two-factor/setup."); }
        var now = DateTimeOffset.UtcNow;
        var pending = Unprotect(actor.TwoFactorPendingSecret)
            ?? throw ApiException.Conflict("Laukianti 2FA paslaptis nebeiššifruojama; pakartoti POST /api/auth/two-factor/setup.");
        var step = Totp.Match(pending, input.Code, now)
            ?? throw ApiException.Invalid("Neteisingas 2FA kodas. Patikrinti programėlę ir įrenginio laiką.");
        actor.TwoFactorEnabled = true;
        actor.TwoFactorSecret = actor.TwoFactorPendingSecret;
        actor.TwoFactorPendingSecret = null;
        actor.TwoFactorLastStep = step;
        actor.TwoFactorFailures = 0;
        actor.TwoFactorLockedUntil = null;
        await db.RecoveryCodes.Where(x => x.ActorId == actorId).ExecuteDeleteAsync(ct);
        var codes = Enumerable.Range(0, RecoveryCodeCount).Select(_ => NewRecoveryCode()).ToArray();
        db.RecoveryCodes.AddRange(codes.Select(code => new RecoveryCode { ActorId = actorId, CodeHash = HashRecovery(code), CreatedAt = now }));
        await db.SaveChangesAsync(ct);
        // Other sessions were opened without the second factor; only the session that enabled it stays active.
        await db.AuthSessions.Where(x => x.ActorId == actorId && x.Id != currentSession && x.RevokedAt == null)
            .ExecuteUpdateAsync(x => x.SetProperty(s => s.RevokedAt, now).SetProperty(s => s.RevokedReason, RevocationReasons.TwoFactorEnabled), ct);
        await transaction.CommitAsync(ct);
        return new(codes);
    }

    public async Task DisableAsync(long actorId, TwoFactorDisableRequest input, Func<Actor, string, bool> passwordMatches, CancellationToken ct)
    {
        RequestBodies.Validate(input);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var actor = await RowLocks.ActorAsync(db, actorId, ct);
        if (!actor.TwoFactorEnabled) { throw ApiException.Conflict("2FA neįjungtas."); }
        var now = DateTimeOffset.UtcNow;
        ThrowIfLocked(actor, now);
        var verified = passwordMatches(actor, input.Password) && await VerifySecondFactorAsync(actor, input.TwoFactorCode, input.RecoveryCode, now, ct);
        if (!verified)
        {
            await RecordFailureAsync(actor, now, ct);
            await transaction.CommitAsync(ct);
            throw ApiException.Invalid("Neteisingas slaptažodis arba 2FA kodas.");
        }
        actor.TwoFactorEnabled = false;
        actor.TwoFactorSecret = null;
        actor.TwoFactorPendingSecret = null;
        actor.TwoFactorLastStep = null;
        actor.TwoFactorFailures = 0;
        actor.TwoFactorLockedUntil = null;
        await db.RecoveryCodes.Where(x => x.ActorId == actorId).ExecuteDeleteAsync(ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    // Login step after a correct password. Runs inside the caller's transaction with the actor row locked.
    public async Task VerifyLoginAsync(Actor actor, LoginRequest input, CancellationToken ct)
    {
        if (input.TwoFactorCode is null && input.RecoveryCode is null)
        {
            throw new ApiException(401, "Šiai paskyrai reikalingas 2FA kodas (twoFactorCode) arba atsarginis kodas (recoveryCode).", Required);
        }
        var now = DateTimeOffset.UtcNow;
        ThrowIfLocked(actor, now);
        if (!await VerifySecondFactorAsync(actor, input.TwoFactorCode, input.RecoveryCode, now, ct))
        {
            await RecordFailureAsync(actor, now, ct);
            throw new ApiException(401, "Neteisingas arba jau panaudotas 2FA kodas.", Required);
        }
        if (actor.TwoFactorFailures != 0 || actor.TwoFactorLockedUntil is not null)
        {
            await db.Actors.Where(x => x.Id == actor.Id).ExecuteUpdateAsync(x => x
                .SetProperty(a => a.TwoFactorFailures, 0).SetProperty(a => a.TwoFactorLockedUntil, (DateTimeOffset?)null), ct);
        }
    }

    private static readonly IReadOnlyDictionary<string, object?> Required = new Dictionary<string, object?> { ["twoFactorRequired"] = true };

    private async Task<bool> VerifySecondFactorAsync(Actor actor, string? code, string? recovery, DateTimeOffset now, CancellationToken ct)
    {
        if (code is not null)
        {
            // A secret encrypted under another key ring (e.g. a DB copied to another host) cannot verify codes; recovery codes still work.
            if (Unprotect(actor.TwoFactorSecret!) is not { } secret) { return false; }
            var step = Totp.Match(secret, code, now);
            // A code (or an older one) is accepted only once: an intercepted code cannot be replayed.
            if (step is null || step <= actor.TwoFactorLastStep) { return false; }
            await db.Actors.Where(x => x.Id == actor.Id).ExecuteUpdateAsync(x => x.SetProperty(a => a.TwoFactorLastStep, step), ct);
            return true;
        }
        var hash = HashRecovery(recovery!);
        // The conditional update consumes the code atomically; a second use matches no unused row.
        return await db.RecoveryCodes.Where(x => x.ActorId == actor.Id && x.CodeHash == hash && x.UsedAt == null)
            .ExecuteUpdateAsync(x => x.SetProperty(r => r.UsedAt, now), ct) == 1;
    }

    private static void ThrowIfLocked(Actor actor, DateTimeOffset now)
    {
        if (actor.TwoFactorLockedUntil is DateTimeOffset until && until > now)
        {
            var seconds = (int)Math.Ceiling((until - now).TotalSeconds);
            throw new ApiException(429, "Per daug neteisingų 2FA bandymų. Bandyti vėliau.", retryAfterSeconds: seconds);
        }
    }

    // After MaxFailures wrong second factors the account's 2FA checks are paused for LockDuration (brute-force limit).
    private Task RecordFailureAsync(Actor actor, DateTimeOffset now, CancellationToken ct)
    {
        var failures = actor.TwoFactorFailures + 1;
        var locked = failures >= MaxFailures;
        return db.Actors.Where(x => x.Id == actor.Id).ExecuteUpdateAsync(x => x
            .SetProperty(a => a.TwoFactorFailures, locked ? 0 : failures)
            .SetProperty(a => a.TwoFactorLockedUntil, locked ? now.Add(LockDuration) : actor.TwoFactorLockedUntil), ct);
    }

    private byte[]? Unprotect(string protectedSecret)
    {
        try { return Convert.FromBase64String(protector.Unprotect(protectedSecret)); }
        catch (CryptographicException) { return null; }
    }

    private static string NewRecoveryCode()
    {
        var chars = RandomNumberGenerator.GetItems<char>(RecoveryAlphabet, 10);
        return new string(chars, 0, 5) + "-" + new string(chars, 5, 5);
    }

    public static byte[] HashRecovery(string code) =>
        SHA256.HashData(Encoding.ASCII.GetBytes(code.Replace("-", "", StringComparison.Ordinal).ToUpperInvariant()));
}
