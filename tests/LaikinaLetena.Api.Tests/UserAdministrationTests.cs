using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace LaikinaLetena.Api.Tests;

public sealed class UserAdministrationTests : ApiTestBase
{
    private const string Password = "Laikina-letena-L2 darbuotojas";

    [Fact]
    public async Task Only_administrators_list_users_with_filters_and_pages()
    {
        var admin = await AccessAsync("admin@example.test");
        var response = await SendAsync(HttpMethod.Get, "/api/users?role=shelterStaff&pageSize=1", admin);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, page.GetProperty("totalPages").GetInt32());
        var item = Assert.Single(page.GetProperty("items").EnumerateArray());
        Assert.Equal("shelterStaff", item.GetProperty("role").GetString());
        Assert.False(item.TryGetProperty("passwordHash", out _));
        Assert.Contains("page=2", page.GetProperty("links").GetProperty("next").GetString());

        var shelterId = item.GetProperty("shelterId").GetInt64();
        var byShelter = await (await SendAsync(HttpMethod.Get, $"/api/users?shelterId={shelterId}", admin)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.All(byShelter.GetProperty("items").EnumerateArray(), x => Assert.Equal(shelterId, x.GetProperty("shelterId").GetInt64()));

        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Get, "/api/users?role=owner", admin)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Get, "/api/users?pageSize=101", admin)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(HttpMethod.Get, "/api/users", null)).StatusCode);
        foreach (var email in new[] { "kaunas@example.test", "caregiver1@example.test" })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(HttpMethod.Get, "/api/users", await AccessAsync(email))).StatusCode);
        }
    }

    [Fact]
    public async Task Administrator_assigns_staff_to_a_shelter_and_old_tokens_stop_working()
    {
        var admin = await AccessAsync("admin@example.test");
        var registered = await (await Client.PostAsJsonAsync("/api/auth/register", new { name = "Nauja darbuotoja", email = "nauja@example.test", password = Password }))
            .Content.ReadFromJsonAsync<JsonElement>();
        var userId = registered.GetProperty("id").GetInt64();
        var beforePromotion = await AccessAsync("nauja@example.test", Password);
        await using var db = Database.OpenContext();
        var shelters = await db.Shelters.OrderBy(x => x.Id).Select(x => x.Id).Take(2).ToArrayAsync();

        var response = await SendAsync(HttpMethod.Patch, $"/api/users/{userId}/role", admin, new { role = "shelterStaff", shelterId = shelters[0] });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var assigned = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("shelterStaff", assigned.GetProperty("role").GetString());
        Assert.Equal(shelters[0], assigned.GetProperty("shelterId").GetInt64());
        Assert.Equal($"/api/shelters/{shelters[0]}", assigned.GetProperty("links").GetProperty("shelter").GetString());

        // Sessions with the previous role claim are revoked.
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(HttpMethod.Get, "/api/auth/me", beforePromotion)).StatusCode);
        var staff = await AccessAsync("nauja@example.test", Password);
        var me = await (await SendAsync(HttpMethod.Get, "/api/auth/me", staff)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("shelterStaff", me.GetProperty("role").GetString());
        Assert.Equal(shelters[0], me.GetProperty("shelterId").GetInt64());

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Patch, $"/api/shelters/{shelters[0]}", staff, new { phone = "+37060011111" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(HttpMethod.Patch, $"/api/shelters/{shelters[1]}", staff, new { phone = "+37060011111" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(HttpMethod.Get, "/api/users", staff)).StatusCode);

        // Repeating the same assignment changes nothing and keeps the current session.
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Patch, $"/api/users/{userId}/role", admin, new { role = "shelterStaff", shelterId = shelters[0] })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Get, "/api/auth/me", staff)).StatusCode);

        var revert = await SendAsync(HttpMethod.Patch, $"/api/users/{userId}/role", admin, new { role = "caregiver", shelterId = (long?)null });
        Assert.Equal(HttpStatusCode.OK, revert.StatusCode);
        Assert.Equal(JsonValueKind.Null, (await revert.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("shelterId").ValueKind);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(HttpMethod.Get, "/api/auth/me", staff)).StatusCode);
    }

    [Fact]
    public async Task Role_assignment_rejects_invalid_unauthorized_and_self_changes()
    {
        var admin = await AccessAsync("admin@example.test");
        await using var db = Database.OpenContext();
        var adminId = await db.Actors.Where(x => x.Email == "admin@example.test").Select(x => x.Id).SingleAsync();
        var caregiverId = await db.Actors.Where(x => x.Email == "caregiver1@example.test").Select(x => x.Id).SingleAsync();
        var shelterId = await db.Shelters.Select(x => x.Id).MinAsync();
        var path = $"/api/users/{caregiverId}/role";

        foreach (var body in new object[]
        {
            new { role = "shelterStaff" },
            new { role = "caregiver", shelterId },
            new { role = "administrator", shelterId },
            new { role = "owner" },
            new { role = "caregiver", extra = true },
            new { role = "shelterStaff", shelterId = 0 },
            new { }
        })
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Patch, path, admin, body)).StatusCode);
        }
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Patch, path, admin, new { role = "shelterStaff", shelterId = 999999 })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Patch, "/api/users/999999/role", admin, new { role = "caregiver" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Patch, "/api/users/0/role", admin, new { role = "caregiver" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await SendAsync(HttpMethod.Patch, $"/api/users/{adminId}/role", admin, new { role = "caregiver" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(HttpMethod.Patch, path, null, new { role = "administrator" })).StatusCode);

        // Self-promotion by a caregiver or staff member is forbidden.
        foreach (var email in new[] { "caregiver1@example.test", "kaunas@example.test" })
        {
            var own = await db.Actors.Where(x => x.Email == email).Select(x => x.Id).SingleAsync();
            Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(HttpMethod.Patch, $"/api/users/{own}/role", await AccessAsync(email), new { role = "administrator" })).StatusCode);
        }
        Assert.Equal("caregiver", await db.Actors.Where(x => x.Id == caregiverId).Select(x => x.Role).SingleAsync());
    }

    [Fact]
    public async Task A_shelter_with_assigned_staff_cannot_be_deleted()
    {
        var admin = await AccessAsync("admin@example.test");
        var created = await (await SendAsync(HttpMethod.Post, "/api/shelters", admin,
            new { name = "Alytaus globos namai", description = "Laikina globa.", city = "Alytus", address = "Miško g. 5", email = "alytus@example.test", phone = "+37060012345" }))
            .Content.ReadFromJsonAsync<JsonElement>();
        var shelterId = created.GetProperty("id").GetInt64();
        await using var db = Database.OpenContext();
        var caregiverId = await db.Actors.Where(x => x.Email == "caregiver2@example.test").Select(x => x.Id).SingleAsync();
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Patch, $"/api/users/{caregiverId}/role", admin, new { role = "shelterStaff", shelterId })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await SendAsync(HttpMethod.Delete, $"/api/shelters/{shelterId}", admin)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Patch, $"/api/users/{caregiverId}/role", admin, new { role = "caregiver" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(HttpMethod.Delete, $"/api/shelters/{shelterId}", admin)).StatusCode);
    }

    private async Task<string> AccessAsync(string email, string? password = null) =>
        (await TokensAsync(email, password)).GetProperty("accessToken").GetString()!;
}
