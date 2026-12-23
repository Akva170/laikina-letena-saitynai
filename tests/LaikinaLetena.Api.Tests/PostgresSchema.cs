using LaikinaLetena.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace LaikinaLetena.Api.Tests;

public sealed class PostgresSchema : IAsyncLifetime
{
    public string Schema { get; } = "lab1_test_" + Guid.NewGuid().ToString("N");
    public string ConnectionString { get; private set; } = "";
    public string Password { get; } = Guid.NewGuid().ToString("N");

    public ShelterDbContext OpenContext(params IInterceptor[] interceptors) => new(new DbContextOptionsBuilder<ShelterDbContext>()
        .AddInterceptors(interceptors)
        .UseNpgsql(ConnectionString, x => x.MigrationsHistoryTable("__EFMigrationsHistory", Schema))
        .ReplaceService<IModelCacheKeyFactory, SchemaModelCacheKeyFactory>().Options, Schema);

    public async Task InitializeAsync()
    {
        var config = new ConfigurationBuilder().AddUserSecrets(typeof(Program).Assembly, optional: true)
            .AddEnvironmentVariables().Build();
        ConnectionString = config.GetConnectionString("ShelterDatabase")
            ?? throw new InvalidOperationException("Testams reikia vietinio DB ryšio per User Secrets.");
        var info = new NpgsqlConnectionStringBuilder(ConnectionString);
        if (info.Database != "laikina_letena" || info.Host is not ("localhost" or "127.0.0.1"))
        {
            throw new InvalidOperationException("Testai leidžiami tik vietinėje projekto DB su atskira unikalia schema.");
        }
        await using var db = OpenContext();
        // Execute the shipped migration SQL, remapping only the fixed lab1 namespace to this fixture's schema.
        var script = db.GetService<IMigrator>().GenerateScript();
        script = System.Text.RegularExpressions.Regex.Replace(script, @"\blab1\b", Schema);
#pragma warning disable EF1002 // Schema consists only of a fixed prefix and a generated GUID; no external input.
        await db.Database.ExecuteSqlRawAsync($"CREATE SCHEMA \"{Schema}\"");
#pragma warning restore EF1002
        await db.Database.ExecuteSqlRawAsync(script);
        await DatabaseSeed.RunAsync(db, Password);
    }

    public async Task DisposeAsync()
    {
        if (string.IsNullOrEmpty(ConnectionString)) { return; }
        if (!System.Text.RegularExpressions.Regex.IsMatch(Schema, "^lab1_test_[a-f0-9]{32}$"))
        {
            throw new InvalidOperationException("Neatpažinta testinės schemos riba.");
        }
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        // Only the unique schema created by this fixture is removed.
        await using var command = new NpgsqlCommand($"DROP SCHEMA IF EXISTS \"{Schema}\" CASCADE", connection);
        await command.ExecuteNonQueryAsync();
    }
}
