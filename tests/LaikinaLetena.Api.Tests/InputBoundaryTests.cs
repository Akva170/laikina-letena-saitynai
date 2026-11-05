using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace LaikinaLetena.Api.Tests;

public sealed class InputBoundaryTests : ApiTestBase
{
    [Theory]
    [InlineData("/api/shelters?city=A%00B")]
    [InlineData("/api/shelters?search=A%00B")]
    [InlineData("/api/animals?search=A%00B")]
    public async Task Null_characters_in_query_text_are_client_errors(string route)
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await Client.GetAsync(route)).StatusCode);
    }

    [Theory]
    [InlineData("/api/shelters/1", "{\"name\":\"A\\u0000B\"}", "admin@example.test")]
    [InlineData("/api/animals/1", "{\"description\":\"Aprašas\\u0000tekstas\"}", "admin@example.test")]
    [InlineData("/api/foster-applications/1", "{\"conditions\":\"Sąlygos\\u0000tekstas\"}", "caregiver1@example.test")]
    [InlineData("/api/foster-applications/1/status", "{\"status\":\"rejected\",\"reason\":\"Pastaba\\u0000tekstas\"}", "admin@example.test")]
    public async Task Null_characters_in_body_text_are_client_errors(string route, string json, string email)
    {
        await LoginAsync(email);
        var response = await Client.PatchAsync(route, new StringContent(json, Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Concurrent_shelter_deletes_return_one_no_content_and_one_not_found()
    {
        await LoginAsync();
        var created = await Client.PostAsJsonAsync("/api/shelters", new
        {
            name = "Šalinimo bandymo prieglauda",
            description = "Tuščia prieglauda lygiagrečiam bandymui.",
            city = "Alytus",
            address = "Miško g. 7",
            email = "delete@example.test",
            phone = "+37060012345"
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt64();
        await using var blocker = Database.OpenContext();
        await using var transaction = await blocker.Database.BeginTransactionAsync();
#pragma warning disable EF1002 // Fixed fixture namespace plus GUID; id is a bound parameter.
        await blocker.Database.ExecuteSqlRawAsync($"SELECT 1 FROM \"{Database.Schema}\".\"shelters\" WHERE \"Id\" = {{0}} FOR UPDATE", id);
#pragma warning restore EF1002
        var first = Client.DeleteAsync($"/api/shelters/{id}");
        var second = Client.DeleteAsync($"/api/shelters/{id}");
        // Wait for both real database requests to block, making the race deterministic.
        await using var observer = new NpgsqlConnection(Database.ConnectionString);
        await observer.OpenAsync();
        await using var command = new NpgsqlCommand("SELECT count(*) FROM pg_stat_activity WHERE usename = current_user AND wait_event_type = 'Lock' AND query LIKE @pattern", observer);
        command.Parameters.AddWithValue("pattern", "%" + Database.Schema + "%");
        var deadline = DateTime.UtcNow.AddSeconds(10);
        var blocked = 0L;
        while (DateTime.UtcNow < deadline)
        {
            blocked = (long)(await command.ExecuteScalarAsync())!;
            if (blocked >= 2) { break; }
            await Task.Delay(25);
        }
        Assert.True(blocked >= 2, "Both HTTP requests must reach the controlled PostgreSQL lock.");
        await transaction.CommitAsync();
        var responses = await Task.WhenAll(first, second);
        Assert.Single(responses, x => x.StatusCode == HttpStatusCode.NoContent);
        Assert.Single(responses, x => x.StatusCode == HttpStatusCode.NotFound);
    }
}
