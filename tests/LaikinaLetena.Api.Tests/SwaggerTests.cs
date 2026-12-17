using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace LaikinaLetena.Api.Tests;

public class SwaggerTests
{
    [Fact]
    public async Task Swagger_serves_its_page_and_local_assets()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient();
        var page = await client.GetAsync("/swagger/index.html");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Equal("text/html", page.Content.Headers.ContentType?.MediaType);
        var html = await page.Content.ReadAsStringAsync();
        Assert.Contains("swagger-ui-bundle.js", html);
        Assert.Contains("swagger-ui.css", html);
        foreach (var asset in new[] { "swagger-ui-bundle.js", "swagger-ui.css", "index.js" })
        {
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/swagger/{asset}")).StatusCode);
        }
        var script = await client.GetStringAsync("/swagger/index.js");
        Assert.Contains("/openapi/v1.json", script);
        Assert.Contains("\"persistAuthorization\":false", script);
        Assert.Contains("configObject.validatorUrl = null", script);
    }

    [Fact]
    public async Task Openapi_marks_only_authorized_operations_with_bearer_security()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient();
        using var json = JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json"));
        var document = json.RootElement;
        var scheme = document.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        Assert.Equal("http", scheme.GetProperty("type").GetString());
        Assert.Equal("bearer", scheme.GetProperty("scheme").GetString());
        Assert.Equal("JWT", scheme.GetProperty("bearerFormat").GetString());
        foreach (var path in document.GetProperty("paths").EnumerateObject())
        {
            foreach (var operation in path.Value.EnumerateObject())
            {
                var publicAuth = path.Name is "/api/auth/login" or "/api/auth/register" or "/api/auth/refresh";
                var requiresLogin = path.Name.Contains("foster-applications") || path.Name.StartsWith("/api/users") ||
                    path.Name is "/api/auth/logout" or "/api/auth/me" ||
                    (path.Name.StartsWith("/api/") && !publicAuth && operation.Name != "get");
                var hasSecurity = operation.Value.TryGetProperty("security", out var security) && security.GetArrayLength() > 0;
                Assert.True(requiresLogin == hasSecurity, $"Incorrect security: {operation.Name} {path.Name}");
                if (hasSecurity)
                {
                    Assert.Equal(0, security[0].GetProperty("Bearer").GetArrayLength());
                }
            }
        }
    }
}
