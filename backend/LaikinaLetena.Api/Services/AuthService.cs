using LaikinaLetena.Api.Contracts;
using LaikinaLetena.Api.Data;
using LaikinaLetena.Api.Infrastructure;
using LaikinaLetena.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LaikinaLetena.Api.Services;

public sealed class AuthService(ShelterDbContext db, TokenService tokens, TwoFactorService twoFactor)
{
    public static bool PasswordMatches(Actor actor, string password) =>
        Hasher.VerifyHashedPassword(actor, actor.PasswordHash, password) != PasswordVerificationResult.Failed;

    private static readonly PasswordHasher<Actor> Hasher = new();
    // Verifying against a fixed hash for unknown e-mail keeps the response time similar to a wrong password.
    private static readonly Lazy<string> UnknownUserHash = new(() => Hasher.HashPassword(new Actor(), Guid.NewGuid().ToString("N")));

    public async Task<Actor> RegisterAsync(RegisterRequest input, CancellationToken ct)
    {
        RequestBodies.Validate(input);
        var email = input.Email.ToLowerInvariant();
        if (await db.Actors.AnyAsync(x => x.Email == email, ct))
        {
            throw ApiException.Conflict("Paskyra su šiuo el. pašto adresu jau yra.");
        }
        // Public registration always creates a caregiver; role and shelter are not accepted from the client.
        var actor = new Actor { Name = input.Name, Email = email, Role = Roles.Caregiver, ShelterId = null };
        actor.PasswordHash = Hasher.HashPassword(actor, input.Password);
        db.Actors.Add(actor);
        await db.SaveChangesAsync(ct); // A concurrent duplicate hits the unique index and is mapped to 409.
        return actor;
    }

    public async Task<TokenResponse> LoginAsync(LoginRequest input, CancellationToken ct)
    {
        RequestBodies.Validate(input);
        var email = input.Email.ToLowerInvariant();
        var actor = await db.Actors.AsNoTracking().SingleOrDefaultAsync(x => x.Email == email, ct);
        var verified = Hasher.VerifyHashedPassword(actor ?? new Actor(), actor?.PasswordHash ?? UnknownUserHash.Value, input.Password);
        if (actor is null || verified == PasswordVerificationResult.Failed)
        {
            throw new ApiException(401, "Neteisingas el. paštas arba slaptažodis.");
        }
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // Every successful password check must re-read under the same lock used by 2FA enable and role changes.
        // Keep it through session creation: enable either precedes this login (factor required) or revokes its session.
        actor = await RowLocks.ActorAsync(db, actor.Id, ct);
        if (actor.TwoFactorEnabled)
        {
            // The second factor is checked only after the password; the row lock serializes attempts and the failure counter.
            try { await twoFactor.VerifyLoginAsync(actor, input, ct); }
            catch (ApiException)
            {
                await transaction.CommitAsync(ct); // keeps the failure counter / consumed code
                throw;
            }
        }
        var now = DateTimeOffset.UtcNow;
        var session = new AuthSession { Id = Guid.NewGuid(), ActorId = actor.Id, CreatedAt = now };
        db.AuthSessions.Add(session);
        var refresh = AddRefreshToken(session.Id, now);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Issue(actor, session.Id, refresh, now);
    }

    public async Task<TokenResponse> RefreshAsync(RefreshRequest input, CancellationToken ct)
    {
        RequestBodies.Validate(input);
        var hash = TokenService.HashRefreshToken(input.RefreshToken) ?? throw InvalidRefresh();
        var sessionId = await db.RefreshTokens.Where(x => x.TokenHash == hash).Select(x => (Guid?)x.SessionId).SingleOrDefaultAsync(ct)
            ?? throw InvalidRefresh();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // The session row lock serializes concurrent refreshes and logout; token state is re-read under the lock.
        var session = await RowLocks.SessionAsync(db, sessionId, ct);
        var token = await db.RefreshTokens.AsNoTracking().SingleOrDefaultAsync(x => x.TokenHash == hash, ct);
        var now = DateTimeOffset.UtcNow;
        if (session is null || token is null || session.RevokedAt is not null) { throw InvalidRefresh(); }
        if (token.UsedAt is not null)
        {
            // A rotated token presented again (replay or a concurrent duplicate) revokes the whole session.
            await RevokeAsync(session.Id, RevocationReasons.Reuse, now, ct);
            await transaction.CommitAsync(ct);
            throw InvalidRefresh();
        }
        if (token.ExpiresAt <= now) { throw InvalidRefresh(); }
        var actor = await db.Actors.AsNoTracking().SingleOrDefaultAsync(x => x.Id == session.ActorId, ct) ?? throw InvalidRefresh();
        await db.RefreshTokens.Where(x => x.Id == token.Id).ExecuteUpdateAsync(x => x.SetProperty(t => t.UsedAt, now), ct);
        var refresh = AddRefreshToken(session.Id, now);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Issue(actor, session.Id, refresh, now);
    }

    public async Task LogoutAsync(Guid sessionId, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await RowLocks.SessionAsync(db, sessionId, ct);
        await RevokeAsync(sessionId, RevocationReasons.Logout, DateTimeOffset.UtcNow, ct);
        await transaction.CommitAsync(ct);
    }

    // Called for every request carrying a signature-valid JWT: a revoked session rejects its access tokens immediately.
    public Task<bool> IsSessionActiveAsync(Guid sessionId, long actorId, CancellationToken ct) =>
        db.AuthSessions.AnyAsync(x => x.Id == sessionId && x.ActorId == actorId && x.RevokedAt == null, ct);

    public Task RevokeAllAsync(long actorId, string reason, CancellationToken ct) =>
        db.AuthSessions.Where(x => x.ActorId == actorId && x.RevokedAt == null)
            .ExecuteUpdateAsync(x => x.SetProperty(s => s.RevokedAt, DateTimeOffset.UtcNow).SetProperty(s => s.RevokedReason, reason), ct);

    private Task RevokeAsync(Guid sessionId, string reason, DateTimeOffset now, CancellationToken ct) =>
        db.AuthSessions.Where(x => x.Id == sessionId && x.RevokedAt == null)
            .ExecuteUpdateAsync(x => x.SetProperty(s => s.RevokedAt, now).SetProperty(s => s.RevokedReason, reason), ct);

    private (string Value, DateTimeOffset ExpiresAt) AddRefreshToken(Guid sessionId, DateTimeOffset now)
    {
        var value = TokenService.NewRefreshToken();
        var expiresAt = now.Add(TokenService.RefreshLifetime);
        db.RefreshTokens.Add(new RefreshToken
        {
            SessionId = sessionId,
            TokenHash = TokenService.HashRefreshToken(value)!,
            CreatedAt = now,
            ExpiresAt = expiresAt
        });
        return (value, expiresAt);
    }

    private TokenResponse Issue(Actor actor, Guid sessionId, (string Value, DateTimeOffset ExpiresAt) refresh, DateTimeOffset now)
    {
        var access = tokens.IssueAccess(actor, sessionId, now);
        return new TokenResponse(access.Token, "Bearer", access.ExpiresAt, refresh.Value, refresh.ExpiresAt);
    }

    private static ApiException InvalidRefresh() => new(401, "Refresh tokenas negalioja, nebegalioja arba jau panaudotas.");
}
