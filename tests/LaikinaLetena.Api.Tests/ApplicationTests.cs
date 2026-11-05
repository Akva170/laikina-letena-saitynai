using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace LaikinaLetena.Api.Tests;

public sealed class ApplicationTests : ApiTestBase
{
    [Fact]
    public async Task Caregiver_can_create_read_edit_and_delete_own_pending_application()
    {
        await LoginAsync("caregiver1@example.test");
        var response = await Client.PostAsJsonAsync("/api/foster-applications", Application(2));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var location = response.Headers.Location!.ToString();
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(4, created.GetProperty("applicantId").GetInt64());
        Assert.Equal("pending", created.GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.OK, (await Client.GetAsync(location)).StatusCode);
        var changed = await Client.PatchAsJsonAsync(location, new { conditions = "Atskiras kambarys ir kasdieniai pasivaikščiojimai." });
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        var patched = await changed.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(created.GetProperty("startDate").GetString(), patched.GetProperty("startDate").GetString());
        Assert.Equal(HttpStatusCode.NoContent, (await Client.DeleteAsync(location)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync(location)).StatusCode);
    }

    [Fact]
    public async Task Lists_are_scoped_and_nested_routes_validate_all_three_ids()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.GetAsync("/api/foster-applications")).StatusCode);
        await LoginAsync("caregiver1@example.test");
        var own = await Client.GetFromJsonAsync<JsonElement>("/api/foster-applications?status=pending&pageSize=2");
        Assert.Equal(3, own.GetProperty("totalCount").GetInt32());
        Assert.All(own.GetProperty("items").EnumerateArray(), x => Assert.Equal(4, x.GetProperty("applicantId").GetInt64()));
        Assert.Equal(HttpStatusCode.Forbidden, (await Client.GetAsync("/api/foster-applications/2")).StatusCode);
        await LoginAsync("kaunas@example.test");
        var scoped = await Client.GetFromJsonAsync<JsonElement>("/api/foster-applications?status=pending&shelterId=1&animalId=1");
        Assert.Equal(1, scoped.GetProperty("totalCount").GetInt32());
        Assert.Equal(HttpStatusCode.Forbidden, (await Client.GetAsync("/api/foster-applications/2")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Client.GetAsync("/api/shelters/1/animals/1/foster-applications/1")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Client.GetAsync("/api/shelters/1/animals/1/foster-applications")).StatusCode);
        await LoginAsync();
        foreach (var route in new[] { "/api/shelters/2/animals/1/foster-applications/1", "/api/shelters/1/animals/2/foster-applications/1", "/api/shelters/2/animals/1/foster-applications" })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync(route)).StatusCode);
        }
    }

    [Fact]
    public async Task Status_workflow_closes_intake_keeps_other_pending_and_requires_manual_reopening()
    {
        await LoginAsync("caregiver2@example.test");
        var other = await Client.PostAsJsonAsync("/api/foster-applications", Application(1));
        Assert.Equal(HttpStatusCode.Created, other.StatusCode);
        var otherLocation = other.Headers.Location!.ToString();
        await LoginAsync("kaunas@example.test");
        Assert.Equal(HttpStatusCode.OK, (await Decide(1, "approved")).StatusCode);
        var animal = await Client.GetFromJsonAsync<JsonElement>("/api/animals/1");
        Assert.False(animal.GetProperty("acceptingApplications").GetBoolean());
        Assert.Equal("pending", (await Client.GetFromJsonAsync<JsonElement>(otherLocation)).GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await Client.PatchAsJsonAsync("/api/animals/1", new { acceptingApplications = true })).StatusCode);
        await LoginAsync("caregiver1@example.test");
        Assert.Equal(HttpStatusCode.Conflict, (await Client.PostAsJsonAsync("/api/foster-applications", Application(1))).StatusCode);
        await LoginAsync();
        Assert.Equal(HttpStatusCode.Conflict, (await Client.DeleteAsync("/api/foster-applications/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Decide(1, "rejected", "Netinkamas perėjimas")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Decide(1, "completed")).StatusCode);
        Assert.False((await Client.GetFromJsonAsync<JsonElement>("/api/animals/1")).GetProperty("acceptingApplications").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, (await Client.PatchAsJsonAsync("/api/animals/1", new { acceptingApplications = true })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Client.DeleteAsync("/api/foster-applications/1")).StatusCode);
    }

    [Fact]
    public async Task Reasons_ownership_and_state_protect_edits_and_decisions()
    {
        await LoginAsync("caregiver2@example.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await Client.PatchAsJsonAsync("/api/foster-applications/1", new { phone = "+37060022222" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client.DeleteAsync("/api/foster-applications/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Decide(1, "approved")).StatusCode);
        await LoginAsync("vilnius@example.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await Decide(1, "approved")).StatusCode);
        await LoginAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await Decide(1, "rejected")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Decide(1, "rejected", "Laikinos globos sąlygos netinkamos.")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Decide(1, "approved")).StatusCode);
        await LoginAsync("caregiver1@example.test");
        Assert.Equal(HttpStatusCode.Conflict, (await Client.PatchAsJsonAsync("/api/foster-applications/1", new { conditions = "Pakeistos sąlygos" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Client.DeleteAsync("/api/foster-applications/1")).StatusCode);
        await LoginAsync();
        Assert.Equal(HttpStatusCode.NoContent, (await Client.DeleteAsync("/api/foster-applications/1")).StatusCode);
    }

    [Fact]
    public async Task Cancelled_approval_requires_reason_and_does_not_reopen_intake()
    {
        await LoginAsync();
        Assert.Equal(HttpStatusCode.OK, (await Decide(1, "approved")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Decide(1, "cancelled", "   ")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Decide(1, "cancelled", "Pasikeitė globėjo galimybės.")).StatusCode);
        Assert.False((await Client.GetFromJsonAsync<JsonElement>("/api/animals/1")).GetProperty("acceptingApplications").GetBoolean());
    }

    [Fact]
    public async Task Untrusted_fields_bad_dates_and_filters_are_client_errors()
    {
        await LoginAsync("caregiver1@example.test");
        foreach (var payload in new object[]
        {
            new { animalId = 1, startDate = "2026-11-10", endDate = "2026-11-10", phone = "+37060012345", conditions = "Tinkamos sąlygos" },
            new { animalId = 1, startDate = "2026-11-10", endDate = "2026-11-09", phone = "+37060012345", conditions = "Tinkamos sąlygos" },
            new { animalId = 1, applicantId = 5, startDate = "2026-11-10", endDate = "2026-11-20", phone = "+37060012345", conditions = "Tinkamos sąlygos" }
        })
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await Client.PostAsJsonAsync("/api/foster-applications", payload)).StatusCode);
        }
        Assert.Equal(HttpStatusCode.NotFound, (await Client.PostAsJsonAsync("/api/foster-applications", Application(99999))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Client.PatchAsJsonAsync("/api/foster-applications/1", new { status = "approved" })).StatusCode);
        foreach (var query in new[] { "status=unknown", "animalId=0", "shelterId=oops", "page=-1" })
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await Client.GetAsync("/api/foster-applications?" + query)).StatusCode);
        }
    }

    [Fact]
    public async Task Concurrent_approvals_allow_exactly_one_active_application()
    {
        await LoginAsync("caregiver2@example.test");
        var created = await Client.PostAsJsonAsync("/api/foster-applications", Application(1));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var otherId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt64();
        await LoginAsync();
        var responses = await Task.WhenAll(Decide(1, "approved"), Decide(otherId, "approved"));
        Assert.Single(responses, x => x.StatusCode == HttpStatusCode.OK);
        Assert.Single(responses, x => x.StatusCode == HttpStatusCode.Conflict);
        await using var db = Database.OpenContext();
        Assert.Equal(1, await db.Applications.CountAsync(x => x.AnimalId == 1 && x.Status == "approved"));
        Assert.Equal(1, await db.Applications.CountAsync(x => x.AnimalId == 1 && x.Status == "pending"));
        Assert.False((await db.Animals.FindAsync(1L))!.AcceptingApplications);
    }

    private Task<HttpResponseMessage> Decide(long id, string status, string? reason = null) =>
        Client.PatchAsJsonAsync($"/api/foster-applications/{id}/status", new { status, reason });

    private static object Application(long animalId) => new
    {
        animalId,
        startDate = "2026-11-10",
        endDate = "2026-11-24",
        phone = "+37060012345",
        conditions = "Atskiras kambarys, kasdienė priežiūra ir pasivaikščiojimai."
    };
}
