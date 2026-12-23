using System.Net;
using System.Net.Http.Json;

namespace LaikinaLetena.Api.Tests;

public sealed class CorsTests : ApiTestBase
{
    [Theory]
    [InlineData("http://localhost:5173")]
    [InlineData("http://127.0.0.1:5173")]
    [InlineData("http://localhost:4173")]
    [InlineData("http://127.0.0.1:4173")]
    public async Task Local_client_preflight_allows_exact_origin_without_credentials(string origin)
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/animals");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");
        var response = await Client.SendAsync(request);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(origin, response.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.False(response.Headers.Contains("Access-Control-Allow-Credentials"));
    }

    [Theory]
    [InlineData("https://unapproved.example.test")]
    [InlineData("http://localhost:51730")]
    [InlineData("http://localhost.evil.test:5173")]
    public async Task Unapproved_origins_receive_no_cors_permission(string origin)
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/animals");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        var response = await Client.SendAsync(request);
        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Allowed_origin_does_not_bypass_authorization()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/animals");
        request.Headers.Add("Origin", "http://127.0.0.1:5173");
        request.Content = JsonContent.Create(new { shelterId = 1, name = "Test", description = "Test animal" });
        var response = await Client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("http://127.0.0.1:5173", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }
}
