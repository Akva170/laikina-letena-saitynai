using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace LaikinaLetena.Api.Tests;

public sealed class NavigationTests : ApiTestBase
{
    [Theory]
    [InlineData("/api/shelters?search=globos&pageSize=2", 5)]
    [InlineData("/api/animals?acceptingApplications=true&pageSize=2", 10)]
    [InlineData("/api/foster-applications?status=pending&pageSize=2", 5)]
    public async Task Pagination_preserves_filters_and_never_duplicates_items(string route, int expectedCount)
    {
        await LoginAsync();
        var ids = new HashSet<long>();
        var pages = 0;
        while (true)
        {
            var response = await Client.GetAsync(route);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var page = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(expectedCount, page.GetProperty("totalCount").GetInt32());
            foreach (var item in page.GetProperty("items").EnumerateArray())
            {
                Assert.True(ids.Add(item.GetProperty("id").GetInt64()));
                foreach (var link in item.GetProperty("links").EnumerateObject().Where(x => x.Name != "status"))
                {
                    Assert.Equal(HttpStatusCode.OK, (await Client.GetAsync(link.Value.GetString())).StatusCode);
                }
            }
            pages++;
            Assert.True(pages <= 5);
            if (!page.GetProperty("links").TryGetProperty("next", out var next)) { break; }
            route = next.GetString()!;
        }
        Assert.Equal(expectedCount, ids.Count);
    }

    [Theory]
    [InlineData("/api/shelters?search=neegzistuojantis")]
    [InlineData("/api/animals?species=other")]
    [InlineData("/api/foster-applications?status=completed")]
    [InlineData("/api/shelters?page=2147483647&pageSize=100")]
    public async Task Empty_results_and_out_of_range_pages_are_successful(string route)
    {
        await LoginAsync();
        var response = await Client.GetAsync(route);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty((await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Invalid_json_and_unknown_fields_produce_problem_details_without_database_information()
    {
        await LoginAsync();
        foreach (var json in new[] { "{", "null", "{\"id\":4}", "{\"name\":123}", "{\"city\":null}" })
        {
            var response = await Client.PatchAsync("/api/shelters/1", new StringContent(json, System.Text.Encoding.UTF8, "application/json"));
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
            var body = await response.Content.ReadAsStringAsync();
            Assert.DoesNotContain("Npgsql", body);
            Assert.DoesNotContain("Password", body);
        }
    }
}
