using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using LaikinaLetena.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace LaikinaLetena.Api.Tests;

public sealed class AuthTests : ApiTestBase
{
    private const string NewPassword = "Laikina-letena-L2 testas";

    [Fact]
    public async Task Valid_credentials_issue_a_bearer_token()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/login", new { email = "admin@example.test", password = Database.Password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl!.NoStore);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Bearer", body.GetProperty("tokenType").GetString());
        Assert.Equal(43, body.GetProperty("refreshToken").GetString()!.Length);
        var now = DateTimeOffset.UtcNow;
        Assert.InRange(body.GetProperty("expiresAt").GetDateTimeOffset() - now, TimeSpan.FromMinutes(14), TimeSpan.FromMinutes(15));
        Assert.InRange(body.GetProperty("refreshTokenExpiresAt").GetDateTimeOffset() - now, TimeSpan.FromDays(6.99), TimeSpan.FromDays(7));

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(body.GetProperty("accessToken").GetString());
        await using var db = Database.OpenContext();
        var admin = await db.Actors.SingleAsync(x => x.Email == "admin@example.test");
        Assert.Equal("HS256", jwt.Header.Alg);
        Assert.Equal(admin.Id.ToString(), jwt.Payload.Sub);
        Assert.Equal("administrator", jwt.Claims.Single(x => x.Type == "role").Value);
        Assert.Equal(TokenService.Issuer, jwt.Issuer);
        Assert.Equal(TokenService.Audience, Assert.Single(jwt.Audiences));
        var sid = Guid.Parse(jwt.Claims.Single(x => x.Type == "sid").Value);
        Assert.True(await db.AuthSessions.AnyAsync(x => x.Id == sid && x.ActorId == admin.Id && x.RevokedAt == null));
        // Only a hash of the refresh token is stored.
        var stored = await db.RefreshTokens.Where(x => x.SessionId == sid).Select(x => x.TokenHash).SingleAsync();
        Assert.Equal(TokenService.HashRefreshToken(body.GetProperty("refreshToken").GetString()!), stored);
    }

    [Fact]
    public async Task Incorrect_credentials_do_not_issue_a_token()
    {
        foreach (var email in new[] { "admin@example.test", "nobody@example.test" })
        {
            var response = await Client.PostAsJsonAsync("/api/auth/login", new { email, password = Guid.NewGuid().ToString("N") });
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Contains("Bearer", response.Headers.WwwAuthenticate.ToString());
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        }
    }

    [Fact]
    public async Task Unknown_input_properties_are_rejected()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/login", new { email = "admin@example.test", password = Database.Password, role = "administrator" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Registration_creates_only_a_caregiver_that_can_sign_in()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/register", new { name = "  Rasa Globėja ", email = " Rasa@Example.TEST ", password = NewPassword });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("/api/auth/me", response.Headers.Location!.ToString());
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Rasa Globėja", created.GetProperty("name").GetString());
        Assert.Equal("rasa@example.test", created.GetProperty("email").GetString());
        Assert.Equal("caregiver", created.GetProperty("role").GetString());
        Assert.Equal(JsonValueKind.Null, created.GetProperty("shelterId").ValueKind);
        Assert.DoesNotContain("password", created.GetRawText(), StringComparison.OrdinalIgnoreCase);

        var tokens = await TokensAsync("rasa@example.test", NewPassword);
        var me = await SendAsync(HttpMethod.Get, "/api/auth/me", tokens.GetProperty("accessToken").GetString());
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        var profile = await me.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(created.GetProperty("id").GetInt64(), profile.GetProperty("id").GetInt64());
        Assert.Equal("caregiver", profile.GetProperty("role").GetString());

        // The new caregiver can use caregiver endpoints but not administrator ones.
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Get, "/api/foster-applications", tokens.GetProperty("accessToken").GetString())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(HttpMethod.Post, "/api/shelters", tokens.GetProperty("accessToken").GetString(),
            new { name = "Nauja", description = "Aprašas", city = "Kaunas", address = "Gatvė 1", email = "n@example.test", phone = "+37060000000" })).StatusCode);
    }

    [Theory]
    [InlineData("administrator")]
    [InlineData("shelterStaff")]
    public async Task Registration_rejects_privileged_fields_without_creating_an_account(string role)
    {
        foreach (var body in new object[]
        {
            new { name = "Įsilaužėlis", email = "intruder@example.test", password = NewPassword, role },
            new { name = "Įsilaužėlis", email = "intruder@example.test", password = NewPassword, shelterId = 1 },
            new { name = "Įsilaužėlis", email = "intruder@example.test", password = NewPassword, id = 1 }
        })
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await Client.PostAsJsonAsync("/api/auth/register", body)).StatusCode);
        }
        await using var db = Database.OpenContext();
        Assert.False(await db.Actors.AnyAsync(x => x.Email == "intruder@example.test"));
    }

    [Fact]
    public async Task Registration_validates_input_and_duplicates()
    {
        var invalid = new object[]
        {
            new { name = "Rasa", email = "rasa@example.test", password = "short-11ch" },
            new { name = "Rasa", email = "not-an-email", password = NewPassword },
            new { name = "R", email = "rasa@example.test", password = NewPassword },
            new { email = "rasa@example.test", password = NewPassword },
            new { name = "Rasa", email = "rasa@example.test", password = new string('x', 129) },
            new { }
        };
        foreach (var body in invalid)
        {
            var response = await Client.PostAsJsonAsync("/api/auth/register", body);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        Assert.Equal(HttpStatusCode.UnsupportedMediaType,
            (await Client.PostAsync("/api/auth/register", new StringContent("name=x", Encoding.UTF8, "text/plain"))).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await Client.PostAsJsonAsync("/api/auth/register", new { name = "Rasa", email = "rasa@example.test", password = NewPassword })).StatusCode);
        foreach (var email in new[] { "RASA@example.test", "admin@example.test" })
        {
            var duplicate = await Client.PostAsJsonAsync("/api/auth/register", new { name = "Kita", email, password = NewPassword });
            Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        }
    }

    [Fact]
    public async Task Refresh_rotates_tokens_without_the_password()
    {
        var first = await TokensAsync("caregiver1@example.test");
        var response = await Client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = first.GetProperty("refreshToken").GetString() });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl!.NoStore);
        var second = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEqual(first.GetProperty("refreshToken").GetString(), second.GetProperty("refreshToken").GetString());
        Assert.NotEqual(first.GetProperty("accessToken").GetString(), second.GetProperty("accessToken").GetString());
        Assert.Equal(Sid(first), Sid(second));
        var me = await SendAsync(HttpMethod.Get, "/api/auth/me", second.GetProperty("accessToken").GetString());
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        Assert.Equal("caregiver", (await me.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("role").GetString());

        // The newest refresh token can be renewed again.
        var third = await Client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = second.GetProperty("refreshToken").GetString() });
        Assert.Equal(HttpStatusCode.OK, third.StatusCode);
    }

    [Fact]
    public async Task Reusing_a_rotated_refresh_token_revokes_the_whole_session()
    {
        var first = await TokensAsync("caregiver1@example.test");
        var second = await (await Client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = first.GetProperty("refreshToken").GetString() }))
            .Content.ReadFromJsonAsync<JsonElement>();

        var reuse = await Client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = first.GetProperty("refreshToken").GetString() });
        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);
        Assert.Contains("Bearer", reuse.Headers.WwwAuthenticate.ToString());

        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = second.GetProperty("refreshToken").GetString() })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(HttpMethod.Get, "/api/auth/me", second.GetProperty("accessToken").GetString())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(HttpMethod.Get, "/api/auth/me", first.GetProperty("accessToken").GetString())).StatusCode);
        await using var db = Database.OpenContext();
        Assert.Equal("refreshReuse", await db.AuthSessions.Where(x => x.Id == Sid(first)).Select(x => x.RevokedReason).SingleAsync());
    }

    [Fact]
    public async Task Concurrent_refreshes_with_one_token_have_exactly_one_winner_and_no_server_errors()
    {
        var tokens = await TokensAsync("caregiver2@example.test");
        var refreshToken = tokens.GetProperty("refreshToken").GetString();
        var responses = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => Client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken })));
        Assert.All(responses, x => Assert.True((int)x.StatusCode < 500));
        Assert.Single(responses, x => x.StatusCode == HttpStatusCode.OK);
        Assert.Equal(5, responses.Count(x => x.StatusCode == HttpStatusCode.Unauthorized));
        // A duplicate is indistinguishable from replay, so the session is revoked under the strict policy.
        var winner = await responses.Single(x => x.StatusCode == HttpStatusCode.OK).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = winner.GetProperty("refreshToken").GetString() })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(HttpMethod.Get, "/api/auth/me", winner.GetProperty("accessToken").GetString())).StatusCode);
    }

    [Fact]
    public async Task Expired_unknown_and_malformed_refresh_tokens_are_rejected()
    {
        var tokens = await TokensAsync("caregiver1@example.test");
        await using (var db = Database.OpenContext())
        {
            var sid = Sid(tokens);
            await db.RefreshTokens.Where(x => x.SessionId == sid).ExecuteUpdateAsync(x => x.SetProperty(t => t.ExpiresAt, DateTimeOffset.UtcNow.AddSeconds(-1)));
        }
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = tokens.GetProperty("refreshToken").GetString() })).StatusCode);
        foreach (var value in new[] { TokenService.NewRefreshToken(), "abc", new string('!', 43), tokens.GetProperty("accessToken").GetString()![..43] })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await Client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = value })).StatusCode);
        }
        foreach (var body in new object[] { new { }, new { refreshToken = "" }, new { refreshToken = new string('a', 101) }, new { refreshToken = "x", extra = 1 } })
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await Client.PostAsJsonAsync("/api/auth/refresh", body)).StatusCode);
        }
    }

    [Fact]
    public async Task Logout_immediately_invalidates_the_session_access_and_refresh_tokens_only()
    {
        var session = await TokensAsync("caregiver1@example.test");
        var other = await TokensAsync("caregiver1@example.test");
        var access = session.GetProperty("accessToken").GetString();
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Get, "/api/foster-applications", access)).StatusCode);

        var logout = await SendAsync(HttpMethod.Post, "/api/auth/logout", access);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Empty(await logout.Content.ReadAsByteArrayAsync());

        // The signed JWT has not expired, yet the revoked session rejects it.
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(HttpMethod.Get, "/api/foster-applications", access)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(HttpMethod.Get, "/api/auth/me", access)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(HttpMethod.Post, "/api/auth/logout", access)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = session.GetProperty("refreshToken").GetString() })).StatusCode);

        // Another device / login of the same user is a separate session.
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Get, "/api/auth/me", other.GetProperty("accessToken").GetString())).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = other.GetProperty("refreshToken").GetString() })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.PostAsync("/api/auth/logout", null)).StatusCode);
    }

    [Fact]
    public async Task Missing_tampered_foreign_expired_and_sessionless_tokens_are_rejected()
    {
        var tokens = await TokensAsync("caregiver1@example.test");
        var access = tokens.GetProperty("accessToken").GetString()!;
        var sid = Sid(tokens).ToString();
        await using var db = Database.OpenContext();
        var caregiver = await db.Actors.SingleAsync(x => x.Email == "caregiver1@example.test");
        var parts = access.Split('.');
        var payload = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(Base64UrlEncoder.Decode(parts[1]))!;
        var forgedPayload = new Dictionary<string, object?>(payload.ToDictionary(x => x.Key, x => (object?)x.Value)) { ["role"] = "administrator" };
        var roleForged = parts[0] + "." + Base64UrlEncoder.Encode(JsonSerializer.Serialize(forgedPayload)) + "." + parts[2];
        var algNone = Base64UrlEncoder.Encode("""{"alg":"none","typ":"JWT"}""") + "." + parts[1] + ".";
        var candidates = new (string Name, string? Token)[]
        {
            ("missing", null),
            ("garbage", "not-a-jwt"),
            ("signature changed", access[..^2] + (access[^2] == 'A' ? "BB" : "AA")),
            ("role claim forged", roleForged),
            ("alg none", algNone),
            ("foreign key", Sign(caregiver.Id, "caregiver", sid, new SymmetricSecurityKey(System.Security.Cryptography.RandomNumberGenerator.GetBytes(64)))),
            ("expired", Sign(caregiver.Id, "caregiver", sid, Key(), expires: DateTime.UtcNow.AddSeconds(-5))),
            ("wrong issuer", Sign(caregiver.Id, "caregiver", sid, Key(), issuer: "evil.example")),
            ("wrong audience", Sign(caregiver.Id, "caregiver", sid, Key(), audience: "other-api")),
            ("no session claim (L1 style)", Sign(caregiver.Id, "caregiver", null, Key())),
            ("unknown session", Sign(caregiver.Id, "caregiver", Guid.NewGuid().ToString(), Key())),
            ("other user's session", Sign(caregiver.Id + 1, "caregiver", sid, Key()))
        };
        foreach (var (name, token) in candidates)
        {
            var response = await SendAsync(HttpMethod.Get, "/api/foster-applications", token);
            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{name}: {(int)response.StatusCode}");
            Assert.Contains("Bearer", response.Headers.WwwAuthenticate.ToString());
        }
        // A correctly signed token with the active session is accepted.
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Get, "/api/foster-applications", Sign(caregiver.Id, "caregiver", sid, Key()))).StatusCode);
    }

    private static SymmetricSecurityKey Key() => new(TestSigningKey.Value);

    private static string Sign(long actorId, string role, string? sid, SecurityKey key, DateTime? expires = null,
        string issuer = TokenService.Issuer, string audience = TokenService.Audience)
    {
        var claims = new List<Claim> { new("sub", actorId.ToString()), new("role", role) };
        if (sid is not null) { claims.Add(new("sid", sid)); }
        var end = expires ?? DateTime.UtcNow.AddMinutes(5);
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(issuer, audience, claims, end.AddMinutes(-10), end,
            new SigningCredentials(key, SecurityAlgorithms.HmacSha256)));
    }

    private static Guid Sid(JsonElement tokens) =>
        Guid.Parse(new JwtSecurityTokenHandler().ReadJwtToken(tokens.GetProperty("accessToken").GetString()).Claims.Single(x => x.Type == "sid").Value);
}
