using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace LaikinaLetena.Api.Tests;

public sealed class AnimalTests : ApiTestBase
{
    [Fact]
    public async Task List_combines_filters_and_returns_composite_resources_and_navigation()
    {
        var response = await Client.GetAsync("/api/animals?shelterId=1&species=dog&sex=male&acceptingApplications=true&search=ams&pageSize=1");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, body.GetProperty("totalCount").GetInt32());
        var animal = body.GetProperty("items")[0];
        Assert.Equal(1, animal.GetProperty("shelter").GetProperty("id").GetInt64());
        Assert.Equal("Kaunas", animal.GetProperty("shelter").GetProperty("city").GetString());
        foreach (var key in new[] { "self", "shelter" })
        {
            Assert.Equal(HttpStatusCode.OK, (await Client.GetAsync(animal.GetProperty("links").GetProperty(key).GetString())).StatusCode);
        }
        var nested = await Client.GetFromJsonAsync<JsonElement>("/api/shelters/1/animals");
        Assert.Equal(2, nested.GetProperty("totalCount").GetInt32());
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync("/api/shelters/99999/animals")).StatusCode);
    }

    [Fact]
    public async Task Staff_can_create_patch_nullable_fields_and_delete_own_shelter_animal()
    {
        await LoginAsync("kaunas@example.test");
        var response = await Client.PostAsJsonAsync("/api/animals", ValidAnimal());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var location = response.Headers.Location!.ToString();
        var patched = await Client.PatchAsJsonAsync(location, new { name = "Rudis", birthDate = (string?)null, photoUrl = (string?)null });
        Assert.Equal(HttpStatusCode.OK, patched.StatusCode);
        var result = await patched.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Rudis", result.GetProperty("name").GetString());
        Assert.Equal("dog", result.GetProperty("species").GetString());
        Assert.Equal(JsonValueKind.Null, result.GetProperty("birthDate").ValueKind);
        Assert.Equal(JsonValueKind.Null, result.GetProperty("photoUrl").ValueKind);
        Assert.Equal(HttpStatusCode.NoContent, (await Client.DeleteAsync(location)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync(location)).StatusCode);
    }

    [Fact]
    public async Task Animal_writes_reject_wrong_roles_parent_changes_and_relationship_deletion()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.PostAsJsonAsync("/api/animals", ValidAnimal())).StatusCode);
        await LoginAsync("caregiver1@example.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await Client.PostAsJsonAsync("/api/animals", ValidAnimal())).StatusCode);
        await LoginAsync("vilnius@example.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await Client.PatchAsJsonAsync("/api/animals/1", new { name = "Svetimas" })).StatusCode);
        await LoginAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await Client.PatchAsJsonAsync("/api/animals/1", new { shelterId = 2 })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Client.DeleteAsync("/api/animals/1")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.PostAsJsonAsync("/api/animals", ValidAnimal(99999))).StatusCode);
    }

    [Theory]
    [InlineData("species=fish")]
    [InlineData("sex=invalid")]
    [InlineData("acceptingApplications=maybe")]
    [InlineData("shelterId=0")]
    [InlineData("pageSize=0")]
    public async Task Invalid_animal_filters_are_rejected(string query)
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await Client.GetAsync("/api/animals?" + query)).StatusCode);
    }

    [Fact]
    public async Task Patch_rejects_empty_null_required_and_invalid_dates()
    {
        await LoginAsync();
        foreach (var patch in new object[] { new { }, new { name = (string?)null }, new { name = "   " }, new { birthDate = "2999-01-01" }, new { photoUrl = "javascript:alert(1)" } })
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await Client.PatchAsJsonAsync("/api/animals/1", patch)).StatusCode);
        }
    }

    private static object ValidAnimal(long shelterId = 1) => new
    {
        shelterId,
        name = "Rudas",
        species = "dog",
        sex = "male",
        birthDate = "2022-01-01",
        description = "Ramus gyvūnas, laukiantis laikinos globos.",
        photoUrl = "/images/rudas.jpg",
        acceptingApplications = true
    };
}
