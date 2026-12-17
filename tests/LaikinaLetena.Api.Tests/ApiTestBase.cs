using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LaikinaLetena.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace LaikinaLetena.Api.Tests;

public abstract class ApiTestBase : IAsyncLifetime
{
    protected PostgresSchema Database { get; } = new();
    protected HttpClient Client { get; private set; } = null!;
    private WebApplicationFactory<Program> app = null!;
    protected virtual bool UseRealHttp => false;

    public async Task InitializeAsync()
    {
        await Database.InitializeAsync();
        app = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseEnvironment("Development").ConfigureLogging(logging => logging.ClearProviders()).ConfigureServices(services =>
            {
                services.RemoveAll<ShelterDbContext>();
                services.AddScoped(_ => Database.OpenContext());
            }));
        if (UseRealHttp) { app.UseKestrel(0); }
        Client = app.CreateClient();
    }

    protected async Task LoginAsync(string email = "admin@example.test")
    {
        var result = await TokensAsync(email);
        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", result.GetProperty("accessToken").GetString());
    }

    protected async Task<JsonElement> TokensAsync(string email = "admin@example.test", string? password = null)
    {
        var response = await Client.PostAsJsonAsync("/api/auth/login", new { email, password = password ?? Database.Password });
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    protected async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string? accessToken, object? body = null)
    {
        using var message = new HttpRequestMessage(method, path);
        if (accessToken is not null) { message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken); }
        if (body is not null) { message.Content = JsonContent.Create(body); }
        return await Client.SendAsync(message);
    }

    public async Task DisposeAsync()
    {
        Client?.Dispose();
        if (app is not null) { await app.DisposeAsync(); }
        await Database.DisposeAsync();
    }
}
