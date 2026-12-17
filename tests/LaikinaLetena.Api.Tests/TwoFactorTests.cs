using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using LaikinaLetena.Api.Models;
using LaikinaLetena.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace LaikinaLetena.Api.Tests;

public sealed class TwoFactorTests : ApiTestBase
{
    [Theory]
    // RFC 6238 appendix B, SHA1 secret "12345678901234567890"; the RFC lists 8 digits, authenticator apps use the last 6.
    [InlineData(59, "287082")]
    [InlineData(1111111109, "081804")]
    [InlineData(1111111111, "050471")]
    [InlineData(1234567890, "005924")]
    [InlineData(2000000000, "279037")]
    [InlineData(20000000000, "353130")]
    public void Totp_matches_the_RFC_6238_test_vectors(long unixSeconds, string expected)
    {
        var secret = Encoding.ASCII.GetBytes("12345678901234567890");
        var time = DateTimeOffset.FromUnixTimeSeconds(unixSeconds);
        Assert.Equal(expected, Totp.Code(secret, Totp.Step(time)));
        Assert.Equal(Totp.Step(time), Totp.Match(secret, expected, time));
        Assert.Equal(Totp.Step(time), Totp.Match(secret, expected, time.AddSeconds(Totp.PeriodSeconds)));
        Assert.Null(Totp.Match(secret, expected, time.AddSeconds(2 * Totp.PeriodSeconds)));
        Assert.Equal("MZXW6YTBOI", Totp.ToBase32("foobar"u8)); // RFC 4648 section 10
    }

    [Fact]
    public async Task Enabling_needs_a_valid_first_code_returns_recovery_codes_and_revokes_other_sessions()
    {
        var other = await TokensAsync("caregiver1@example.test");
        var current = Access(await TokensAsync("caregiver1@example.test"));
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(HttpMethod.Post, "/api/auth/two-factor/setup", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await SendAsync(HttpMethod.Post, "/api/auth/two-factor/enable", current, new { code = "123456" })).StatusCode);

        var setup = await SendAsync(HttpMethod.Post, "/api/auth/two-factor/setup", current);
        Assert.Equal(HttpStatusCode.OK, setup.StatusCode);
        Assert.True(setup.Headers.CacheControl!.NoStore);
        var body = await setup.Content.ReadFromJsonAsync<JsonElement>();
        var secretText = body.GetProperty("secret").GetString()!;
        Assert.Matches("^[A-Z2-7]{32}$", secretText);
        Assert.StartsWith("otpauth://totp/Laikina%20letena:caregiver1%40example.test?secret=" + secretText, body.GetProperty("otpauthUri").GetString());
        var secret = FromBase32(secretText);

        foreach (var invalid in new object[] { new { code = WrongCode(secret) }, new { code = "12345" }, new { code = "１２３４５６" }, new { code = "123456", extra = 1 } })
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Post, "/api/auth/two-factor/enable", current, invalid)).StatusCode);
        }
        var enabled = await SendAsync(HttpMethod.Post, "/api/auth/two-factor/enable", current, new { code = Code(secret) });
        Assert.Equal(HttpStatusCode.OK, enabled.StatusCode);
        Assert.True(enabled.Headers.CacheControl!.NoStore);
        var recovery = (await enabled.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("recoveryCodes").EnumerateArray().Select(x => x.GetString()!).ToArray();
        Assert.Equal(10, recovery.Distinct().Count());
        Assert.All(recovery, x => Assert.Matches("^[A-Z2-7]{5}-[A-Z2-7]{5}$", x));

        var me = await (await SendAsync(HttpMethod.Get, "/api/auth/me", current)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(me.GetProperty("twoFactorEnabled").GetBoolean());
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(HttpMethod.Get, "/api/auth/me", Access(other))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = other.GetProperty("refreshToken").GetString() })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await SendAsync(HttpMethod.Post, "/api/auth/two-factor/setup", current)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await SendAsync(HttpMethod.Post, "/api/auth/two-factor/enable", current, new { code = Code(secret, 1) })).StatusCode);

        await using var db = Database.OpenContext();
        var actor = await db.Actors.SingleAsync(x => x.Email == "caregiver1@example.test");
        Assert.True(actor.TwoFactorEnabled);
        Assert.Null(actor.TwoFactorPendingSecret);
        Assert.DoesNotContain(secretText, actor.TwoFactorSecret);
        Assert.DoesNotContain(Convert.ToBase64String(secret), actor.TwoFactorSecret);
        var hashes = await db.RecoveryCodes.Where(x => x.ActorId == actor.Id).Select(x => x.CodeHash).ToListAsync();
        Assert.Equal(10, hashes.Count);
        Assert.All(hashes, x => Assert.Equal(32, x.Length));
    }

    [Fact]
    public async Task Login_requires_a_fresh_code_or_an_unused_recovery_code()
    {
        var (secret, recovery, _) = await EnableAsync("caregiver1@example.test");
        var missing = await LoginAsync("caregiver1@example.test", null, null);
        Assert.Equal(HttpStatusCode.Unauthorized, missing.StatusCode);
        Assert.Contains("Bearer", missing.Headers.WwwAuthenticate.ToString());
        Assert.True((await missing.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("twoFactorRequired").GetBoolean());
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync("caregiver1@example.test", WrongCode(secret), null)).StatusCode);
        // A wrong password with a valid code reveals nothing about 2FA and does not consume the code.
        var wrongPassword = await Client.PostAsJsonAsync("/api/auth/login", new { email = "caregiver1@example.test", password = "neteisingas-slaptazodis", twoFactorCode = Code(secret, 1) });
        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.False((await wrongPassword.Content.ReadFromJsonAsync<JsonElement>()).TryGetProperty("twoFactorRequired", out _));

        var next = Code(secret, 1);
        var accepted = await LoginAsync("caregiver1@example.test", next, null);
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        var tokens = await accepted.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Get, "/api/auth/me", Access(tokens))).StatusCode);
        // Refresh keeps a session that already passed 2FA alive without a new code.
        Assert.Equal(HttpStatusCode.OK, (await Client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = tokens.GetProperty("refreshToken").GetString() })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync("caregiver1@example.test", next, null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync("caregiver1@example.test", Code(secret), null)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await LoginAsync("caregiver1@example.test", null, recovery[0].ToLowerInvariant().Replace("-", ""))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync("caregiver1@example.test", null, recovery[0])).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await LoginAsync("caregiver1@example.test", Code(secret, 1), recovery[1])).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await LoginAsync("caregiver1@example.test", "12a456", null)).StatusCode);
        // Accounts without 2FA keep the L2 login unchanged.
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync("caregiver2@example.test", null, null)).StatusCode);
    }

    [Fact]
    public async Task Concurrent_logins_with_one_code_have_exactly_one_winner()
    {
        var (secret, _, _) = await EnableAsync("caregiver1@example.test");
        var code = Code(secret, 1);
        var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => LoginAsync("caregiver1@example.test", code, null)));
        Assert.Equal(1, results.Count(x => x.StatusCode == HttpStatusCode.OK));
        Assert.Equal(4, results.Count(x => x.StatusCode == HttpStatusCode.Unauthorized));
    }

    [Fact]
    public async Task Repeated_wrong_codes_lock_2fa_checks_without_server_errors()
    {
        var (secret, recovery, access) = await EnableAsync("caregiver2@example.test");
        for (var attempt = 1; attempt <= TwoFactorService.MaxFailures; attempt++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync("caregiver2@example.test", WrongCode(secret), null)).StatusCode);
        }
        var locked = await LoginAsync("caregiver2@example.test", Code(secret, 1), null);
        Assert.Equal((HttpStatusCode)429, locked.StatusCode);
        Assert.InRange(locked.Headers.RetryAfter!.Delta!.Value.TotalSeconds, 1, TwoFactorService.LockDuration.TotalSeconds);
        Assert.Equal("application/problem+json", locked.Content.Headers.ContentType!.MediaType);
        Assert.Equal((HttpStatusCode)429, (await LoginAsync("caregiver2@example.test", null, recovery[0])).StatusCode);
        Assert.Equal((HttpStatusCode)429, (await SendAsync(HttpMethod.Post, "/api/auth/two-factor/disable", access, new { password = Database.Password, recoveryCode = recovery[0] })).StatusCode);
        // Without the right password the lock is not disclosed.
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.PostAsJsonAsync("/api/auth/login", new { email = "caregiver2@example.test", password = "neteisingas-slaptazodis" })).StatusCode);

        await using (var db = Database.OpenContext())
        {
            await db.Actors.Where(x => x.Email == "caregiver2@example.test")
                .ExecuteUpdateAsync(x => x.SetProperty(a => a.TwoFactorLockedUntil, DateTimeOffset.UtcNow.AddSeconds(-1)));
        }
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync("caregiver2@example.test", null, recovery[0])).StatusCode);
        await using var check = Database.OpenContext();
        Assert.Equal(0, (await check.Actors.SingleAsync(x => x.Email == "caregiver2@example.test")).TwoFactorFailures);
    }

    [Fact]
    public async Task Disabling_needs_the_password_and_a_second_factor()
    {
        var (secret, recovery, access) = await EnableAsync("caregiver1@example.test");
        var disable = (object body) => SendAsync(HttpMethod.Post, "/api/auth/two-factor/disable", access, body);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(HttpMethod.Post, "/api/auth/two-factor/disable", null, new { password = Database.Password, recoveryCode = recovery[0] })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await disable(new { password = "neteisingas-slaptazodis", recoveryCode = recovery[0] })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await disable(new { password = Database.Password })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await disable(new { password = Database.Password, twoFactorCode = Code(secret, 1), recoveryCode = recovery[0] })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await disable(new { password = Database.Password, twoFactorCode = WrongCode(secret) })).StatusCode);

        var done = await disable(new { password = Database.Password, recoveryCode = recovery[0] });
        Assert.Equal(HttpStatusCode.NoContent, done.StatusCode);
        Assert.Empty(await done.Content.ReadAsByteArrayAsync());
        Assert.Equal(HttpStatusCode.Conflict, (await disable(new { password = Database.Password, recoveryCode = recovery[1] })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync("caregiver1@example.test", null, null)).StatusCode);
        var me = await (await SendAsync(HttpMethod.Get, "/api/auth/me", access)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(me.GetProperty("twoFactorEnabled").GetBoolean());

        await using var db = Database.OpenContext();
        var actor = await db.Actors.SingleAsync(x => x.Email == "caregiver1@example.test");
        Assert.Null(actor.TwoFactorSecret);
        Assert.Equal(0, actor.TwoFactorFailures);
        Assert.False(await db.RecoveryCodes.AnyAsync(x => x.ActorId == actor.Id));
    }

    private async Task<(byte[] Secret, string[] Recovery, string Access)> EnableAsync(string email)
    {
        var access = Access(await TokensAsync(email));
        var setup = await (await SendAsync(HttpMethod.Post, "/api/auth/two-factor/setup", access)).Content.ReadFromJsonAsync<JsonElement>();
        var secret = FromBase32(setup.GetProperty("secret").GetString()!);
        var enabled = await SendAsync(HttpMethod.Post, "/api/auth/two-factor/enable", access, new { code = Code(secret) });
        Assert.Equal(HttpStatusCode.OK, enabled.StatusCode);
        var recovery = (await enabled.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("recoveryCodes").EnumerateArray().Select(x => x.GetString()!).ToArray();
        return (secret, recovery, access);
    }

    private Task<HttpResponseMessage> LoginAsync(string email, string? code, string? recovery) =>
        Client.PostAsJsonAsync("/api/auth/login", new Dictionary<string, string?>
        {
            ["email"] = email,
            ["password"] = Database.Password,
            ["twoFactorCode"] = code,
            ["recoveryCode"] = recovery
        }.Where(x => x.Value is not null).ToDictionary());

    private static string Access(JsonElement tokens) => tokens.GetProperty("accessToken").GetString()!;

    internal static string Code(byte[] secret, int offset = 0) => Totp.Code(secret, Totp.Step(DateTimeOffset.UtcNow) + offset);

    // A 6-digit value that is not valid for any step near the current time.
    internal static string WrongCode(byte[] secret)
    {
        var near = Enumerable.Range(-3, 7).Select(x => Code(secret, x)).ToHashSet();
        return Enumerable.Range(0, 1000).Select(x => x.ToString("D6")).First(x => !near.Contains(x));
    }

    // Independent RFC 4648 decoder so the test does not trust the server's encoder.
    internal static byte[] FromBase32(string text)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var bytes = new List<byte>();
        int buffer = 0, bits = 0;
        foreach (var symbol in text)
        {
            buffer = (buffer << 5) | alphabet.IndexOf(symbol, StringComparison.Ordinal);
            bits += 5;
            if (bits >= 8) { bytes.Add((byte)(buffer >> (bits - 8))); bits -= 8; }
        }
        return [.. bytes];
    }
}
