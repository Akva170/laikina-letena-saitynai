using System.Data.Common;
using System.IdentityModel.Tokens.Jwt;
using LaikinaLetena.Api.Contracts;
using LaikinaLetena.Api.Data;
using LaikinaLetena.Api.Infrastructure;
using LaikinaLetena.Api.Models;
using LaikinaLetena.Api.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace LaikinaLetena.Api.Tests;

// Real PostgreSQL transactions, with command barriers instead of hoping two requests overlap.
public sealed class LoginConcurrencyTests : IAsyncLifetime
{
    private readonly PostgresSchema database = new();
    private readonly EphemeralDataProtectionProvider protection = new();
    private readonly TokenService tokens = new(new ConfigurationBuilder().AddInMemoryCollection(
        new Dictionary<string, string?> { ["Jwt:SigningKey"] = Convert.ToBase64String(TestSigningKey.Value) }).Build());
    private const string Email = "caregiver1@example.test";
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(15);

    public Task InitializeAsync() => database.InitializeAsync();
    public Task DisposeAsync() => database.DisposeAsync();
    private AuthService Auth(ShelterDbContext db) => new(db, tokens, new(db, protection));
    private LoginRequest Login() => new() { Email = Email, Password = database.Password };

    [Fact]
    public async Task Enable_committing_after_login_lookup_requires_a_factor_and_creates_no_session()
    {
        var (actorId, currentSession, code) = await PrepareAsync();
        var barrier = new CommandBarrier(beforeSessionInsert: false);
        await using var loginDb = database.OpenContext(barrier);
        var login = Auth(loginDb).LoginAsync(Login(), CancellationToken.None);
        await barrier.Reached.Task.WaitAsync(Deadline);
        RecoveryCodesResponse recovery;
        try
        {
            await using var enableDb = database.OpenContext();
            recovery = await new TwoFactorService(enableDb, protection).EnableAsync(actorId, currentSession,
                new() { Code = code }, CancellationToken.None);
        }
        finally { barrier.Release.TrySetResult(); }

        var error = await Assert.ThrowsAsync<ApiException>(() => login);
        Assert.Equal(401, error.Status);
        Assert.Equal(true, error.Extensions["twoFactorRequired"]);
        await using var check = database.OpenContext();
        Assert.Equal(1, await check.AuthSessions.CountAsync(x => x.ActorId == actorId));
        // A wrong password must still reveal no factor requirement and consume no recovery code.
        var wrong = Login();
        wrong.Password = "incorrect-password";
        wrong.RecoveryCode = recovery.RecoveryCodes[0];
        var invalid = await Assert.ThrowsAsync<ApiException>(() => Auth(check).LoginAsync(wrong, CancellationToken.None));
        Assert.Equal(401, invalid.Status);
        Assert.Empty(invalid.Extensions);
        await using var validDb = database.OpenContext();
        var valid = Login();
        valid.RecoveryCode = recovery.RecoveryCodes[0];
        var accepted = await Auth(validDb).LoginAsync(valid, CancellationToken.None);
        Assert.False(string.IsNullOrEmpty(accepted.AccessToken));
    }

    [Fact]
    public async Task Login_holds_the_actor_until_session_creation_then_enable_revokes_that_session()
    {
        var (actorId, currentSession, code) = await PrepareAsync();
        var barrier = new CommandBarrier(beforeSessionInsert: true);
        await using var loginDb = database.OpenContext(barrier);
        await using var enableDb = database.OpenContext();
        await loginDb.Database.OpenConnectionAsync();
        await enableDb.Database.OpenConnectionAsync();
        var loginPid = ((NpgsqlConnection)loginDb.Database.GetDbConnection()).ProcessID;
        var enablePid = ((NpgsqlConnection)enableDb.Database.GetDbConnection()).ProcessID;
        var login = Auth(loginDb).LoginAsync(Login(), CancellationToken.None);
        await barrier.Reached.Task.WaitAsync(Deadline);
        var enable = new TwoFactorService(enableDb, protection).EnableAsync(actorId, currentSession,
            new() { Code = code }, CancellationToken.None);
        bool blocked;
        try { blocked = await WaitForBlockAsync(enablePid, loginPid, enable); }
        finally { barrier.Release.TrySetResult(); }
        var issued = await login.WaitAsync(Deadline);
        await enable.WaitAsync(Deadline);
        Assert.True(blocked, "Enable must wait on the login actor lock before login's session is saved.");
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(issued.AccessToken);
        var sessionId = Guid.Parse(jwt.Claims.Single(x => x.Type == "sid").Value);
        await using var check = database.OpenContext();
        var session = await check.AuthSessions.SingleAsync(x => x.Id == sessionId);
        Assert.NotNull(session.RevokedAt);
        Assert.Equal(RevocationReasons.TwoFactorEnabled, session.RevokedReason);
        Assert.False(await Auth(check).IsSessionActiveAsync(sessionId, actorId, CancellationToken.None));
        var refreshError = await Assert.ThrowsAsync<ApiException>(() => Auth(check).RefreshAsync(
            new() { RefreshToken = issued.RefreshToken }, CancellationToken.None));
        Assert.Equal(401, refreshError.Status);
        Assert.Null((await check.AuthSessions.SingleAsync(x => x.Id == currentSession)).RevokedAt);
    }

    [Fact]
    public async Task Login_issues_current_role_claims_after_a_concurrent_role_change()
    {
        var barrier = new CommandBarrier(beforeSessionInsert: false);
        await using var loginDb = database.OpenContext(barrier);
        var login = Auth(loginDb).LoginAsync(Login(), CancellationToken.None);
        await barrier.Reached.Task.WaitAsync(Deadline);
        try
        {
            await using var changeDb = database.OpenContext();
            await using var transaction = await changeDb.Database.BeginTransactionAsync();
            var actor = await RowLocks.ActorAsync(changeDb,
                await changeDb.Actors.Where(x => x.Email == Email).Select(x => x.Id).SingleAsync(), CancellationToken.None);
            actor.Role = Roles.Administrator;
            await changeDb.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        finally { barrier.Release.TrySetResult(); }
        var issued = await login.WaitAsync(Deadline);
        Assert.Equal(Roles.Administrator, new JwtSecurityTokenHandler().ReadJwtToken(issued.AccessToken)
            .Claims.Single(x => x.Type == "role").Value);
    }

    private async Task<(long ActorId, Guid SessionId, string Code)> PrepareAsync()
    {
        TokenResponse issued;
        await using (var db = database.OpenContext()) { issued = await Auth(db).LoginAsync(Login(), CancellationToken.None); }
        var sessionId = Guid.Parse(new JwtSecurityTokenHandler().ReadJwtToken(issued.AccessToken).Claims.Single(x => x.Type == "sid").Value);
        await using var setupDb = database.OpenContext();
        var actorId = await setupDb.Actors.Where(x => x.Email == Email).Select(x => x.Id).SingleAsync();
        var setup = await new TwoFactorService(setupDb, protection).SetupAsync(actorId, CancellationToken.None);
        return (actorId, sessionId, TwoFactorTests.Code(TwoFactorTests.FromBase32(setup.Secret)));
    }

    private async Task<bool> WaitForBlockAsync(int waitingPid, int holdingPid, Task operation)
    {
        await using var observer = new NpgsqlConnection(database.ConnectionString);
        await observer.OpenAsync();
        using var timeout = new CancellationTokenSource(Deadline);
        while (!operation.IsCompleted)
        {
            await using var query = new NpgsqlCommand("SELECT @holder = ANY(pg_blocking_pids(@waiting))", observer);
            query.Parameters.AddWithValue("holder", holdingPid);
            query.Parameters.AddWithValue("waiting", waitingPid);
            if (await query.ExecuteScalarAsync(timeout.Token) is true) { return true; }
            await Task.Delay(20, timeout.Token);
        }
        return false;
    }

    private sealed class CommandBarrier(bool beforeSessionInsert) : DbCommandInterceptor
    {
        public TaskCompletionSource Reached { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int paused;

        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            if (beforeSessionInsert && command.CommandText.Contains("INSERT INTO", StringComparison.Ordinal) &&
                command.CommandText.Contains("auth_sessions", StringComparison.Ordinal)) { await PauseAsync(cancellationToken); }
            return result;
        }

        public override async ValueTask<DbDataReader> ReaderExecutedAsync(DbCommand command, CommandExecutedEventData eventData,
            DbDataReader result, CancellationToken cancellationToken = default)
        {
            if (!beforeSessionInsert && command.CommandText.Contains("actors", StringComparison.Ordinal) &&
                !command.CommandText.Contains("FOR UPDATE", StringComparison.Ordinal)) { await PauseAsync(cancellationToken); }
            return result;
        }

        private async Task PauseAsync(CancellationToken ct)
        {
            if (Interlocked.Exchange(ref paused, 1) != 0) { return; }
            Reached.TrySetResult();
            await Release.Task.WaitAsync(Deadline, ct);
        }
    }
}
