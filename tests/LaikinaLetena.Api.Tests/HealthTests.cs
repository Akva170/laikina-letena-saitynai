using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace LaikinaLetena.Api.Tests;

public class HealthTests
{
    [Fact]
    public async Task Health_returns_success_without_a_database_connection()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient();
        var response = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
