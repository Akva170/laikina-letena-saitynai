using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace LaikinaLetena.Api.Tests;

public sealed class AuthTests : ApiTestBase
{
    [Fact]
    public async Task Valid_credentials_issue_a_bearer_token()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/login", new { email = "admin@example.test", password = Database.Password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Bearer", body.GetProperty("tokenType").GetString());
        Assert.NotEmpty(body.GetProperty("accessToken").GetString()!);
    }

    [Fact]
    public async Task Incorrect_credentials_do_not_issue_a_token()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/login", new { email = "admin@example.test", password = Guid.NewGuid().ToString("N") });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Unknown_input_properties_are_rejected()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/login", new { email = "admin@example.test", password = Database.Password, role = "administrator" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
