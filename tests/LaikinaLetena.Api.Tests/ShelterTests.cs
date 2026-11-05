using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace LaikinaLetena.Api.Tests;

public sealed class ShelterTests : ApiTestBase
{
    [Fact]
    public async Task Public_list_filters_paginates_and_links_to_details()
    {
        var response = await Client.GetAsync("/api/shelters?city=Kaunas&page=1&pageSize=1");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, body.GetProperty("totalCount").GetInt32());
        var item = body.GetProperty("items")[0];
        Assert.Equal("Kaunas", item.GetProperty("city").GetString());
        Assert.Equal(HttpStatusCode.OK, (await Client.GetAsync(item.GetProperty("links").GetProperty("self").GetString())).StatusCode);
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=101")]
    [InlineData("page=invalid")]
    public async Task Invalid_paging_is_a_client_error(string query)
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await Client.GetAsync("/api/shelters?" + query)).StatusCode);
    }

    [Fact]
    public async Task Administrator_can_create_patch_and_delete_an_empty_shelter()
    {
        await LoginAsync();
        var response = await Client.PostAsJsonAsync("/api/shelters", new
        {
            name = "Testinė prieglauda",
            description = "Prasmingas prieglaudos aprašymas.",
            city = "Alytus",
            address = "Miško g. 5",
            email = "alytaus@example.test",
            phone = "+37060012345"
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        var location = response.Headers.Location!.ToString();
        var patch = await Client.PatchAsJsonAsync(location, new { city = "Marijampolė" });
        Assert.Equal(HttpStatusCode.OK, patch.StatusCode);
        var body = await patch.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Testinė prieglauda", body.GetProperty("name").GetString());
        Assert.Equal("Marijampolė", body.GetProperty("city").GetString());
        var deletion = await Client.DeleteAsync(location);
        Assert.Equal(HttpStatusCode.NoContent, deletion.StatusCode);
        Assert.Empty(await deletion.Content.ReadAsByteArrayAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync(location)).StatusCode);
    }

    [Fact]
    public async Task Relationships_and_ownership_prevent_invalid_changes()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.DeleteAsync("/api/shelters/1")).StatusCode);
        await LoginAsync("kaunas@example.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await Client.PatchAsJsonAsync("/api/shelters/2", new { city = "Kaunas" })).StatusCode);
        await LoginAsync();
        Assert.Equal(HttpStatusCode.Conflict, (await Client.DeleteAsync("/api/shelters/1")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync("/api/shelters/999999")).StatusCode);
    }
}
