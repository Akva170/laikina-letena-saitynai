using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using LaikinaLetena.Api.Data;
using LaikinaLetena.Api.Tests;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

internal static class UiTestHost
{
    public static async Task Main()
    {
        // Opt-in local browser acceptance host. The existing lab1 schema and its accounts are never modified.
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../"));
        var sessionPath = Path.Combine(root, ".local", "lab3-ui-session.json");
        var stopPath = sessionPath + ".stop";
        Directory.CreateDirectory(Path.GetDirectoryName(sessionPath)!);
        if (File.Exists(sessionPath) || File.Exists(stopPath))
        {
            throw new InvalidOperationException("UI test host session already exists. Stop the previous host before starting another.");
        }
        var database = new PostgresSchema();
        try
        {
            await database.InitializeAsync();
            await using var app = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
                .UseContentRoot(Path.Combine(root, "backend", "LaikinaLetena.Api"))
                .UseEnvironment("Development").ConfigureLogging(logging => logging.ClearProviders()).ConfigureServices(services =>
                {
                    services.RemoveAll<ShelterDbContext>();
                    services.AddScoped(_ => database.OpenContext());
                    services.AddSingleton<IStartupFilter>(new FixtureMarker(database.Schema));
                }));
            app.UseKestrel(0);
            using var client = app.CreateClient();
            await File.WriteAllTextAsync(sessionPath, JsonSerializer.Serialize(new
            {
                apiUrl = client.BaseAddress!.ToString().TrimEnd('/'),
                password = database.Password,
                schema = database.Schema
            }));
            Console.WriteLine($"Disposable UI test host ready. Local session metadata: {sessionPath}");
            Console.WriteLine("Stop: create the same path with .stop suffix. Automatically stops after 60 minutes.");
            var deadline = DateTimeOffset.UtcNow.AddMinutes(60);
            while (!File.Exists(stopPath) && DateTimeOffset.UtcNow < deadline) { await Task.Delay(500); }
        }
        finally
        {
            // Both paths are fixed inside the repository .local directory and created only by this test workflow.
            if (File.Exists(sessionPath))
            {
                File.Delete(sessionPath);
            }

            if (File.Exists(stopPath))
            {
                File.Delete(stopPath);
            }

            await database.DisposeAsync();
            Console.WriteLine("Disposable UI schema removed.");
        }
    }
}

internal sealed class FixtureMarker(string schema) : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use(async (context, continuation) =>
        {
            context.Response.Headers["X-Lab3-Test-Schema"] = schema;
            await continuation();
        });
        next(app);
    };
}
