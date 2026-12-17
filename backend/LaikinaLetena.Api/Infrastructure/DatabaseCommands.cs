using LaikinaLetena.Api.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace LaikinaLetena.Api.Infrastructure;

public static class DatabaseCommands
{
    public static async Task<int> RunAsync(IConfiguration configuration, bool initialize)
    {
        var connectionString = configuration.GetConnectionString("ShelterDatabase")
            ?? throw new InvalidOperationException("Vietinis DB ryšys nesukonfigūruotas.");
        var connectionInfo = new NpgsqlConnectionStringBuilder(connectionString);
        if (connectionInfo.Host is not ("localhost" or "127.0.0.1") || connectionInfo.Database != "laikina_letena")
        {
            throw new InvalidOperationException("L1 DB komanda leidžiama tik vietinei laikina_letena bazei.");
        }
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using (var command = new NpgsqlCommand("SELECT current_database(), current_user", connection))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            await reader.ReadAsync();
            Console.WriteLine($"Database: {reader.GetString(0)}; role: {reader.GetString(1)}; authenticated connection: OK");
        }
        await using (var command = new NpgsqlCommand("SELECT schemaname, tablename FROM pg_tables WHERE schemaname NOT IN ('pg_catalog','information_schema') ORDER BY 1,2", connection))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync()) { Console.WriteLine($"Existing table: {reader.GetString(0)}.{reader.GetString(1)}"); }
        }
        if (!initialize)
        {
            // Read-only audit of the existing working schema; never initialize it here.
            await using var tables = new NpgsqlCommand("""
                SELECT to_regclass('lab1.shelters') IS NOT NULL
                   AND to_regclass('lab1.animals') IS NOT NULL
                   AND to_regclass('lab1.foster_applications') IS NOT NULL
                """, connection);
            if ((bool)(await tables.ExecuteScalarAsync())! is false)
            {
                Console.WriteLine("Read-only lab1 audit skipped: domain tables are not initialized; no data changed.");
                return 0;
            }
            await using var counts = new NpgsqlCommand("""
                SELECT
                  (SELECT count(*) FROM lab1.shelters),
                  (SELECT count(*) FROM lab1.animals),
                  (SELECT count(*) FROM lab1.foster_applications),
                  (SELECT count(*) FROM lab1.shelters WHERE length(trim("Name")) > 1 AND length(trim("Description")) > 0),
                  (SELECT count(*) FROM lab1.animals WHERE length(trim("Name")) > 0 AND length(trim("Description")) > 0),
                  (SELECT count(*) FROM lab1.foster_applications WHERE length(trim("Conditions")) >= 5 AND "EndDate" > "StartDate"),
                  (SELECT count(*) FROM lab1.animals a LEFT JOIN lab1.shelters s ON a."ShelterId" = s."Id" WHERE s."Id" IS NULL),
                  (SELECT count(*) FROM lab1.foster_applications f LEFT JOIN lab1.animals a ON f."AnimalId" = a."Id" WHERE a."Id" IS NULL)
                """, connection);
            await using var audit = await counts.ExecuteReaderAsync();
            await audit.ReadAsync();
            Console.WriteLine($"Read-only lab1 audit: shelters={audit.GetInt64(0)}; animals={audit.GetInt64(1)}; applications={audit.GetInt64(2)}; meaningful={audit.GetInt64(3)}/{audit.GetInt64(4)}/{audit.GetInt64(5)}; orphan_animals={audit.GetInt64(6)}; orphan_applications={audit.GetInt64(7)}.");
            return 0;
        }
        await using var guard = new NpgsqlCommand("SELECT EXISTS (SELECT 1 FROM pg_tables WHERE schemaname = 'lab1') AND to_regclass('lab1.\"__EFMigrationsHistory\"') IS NULL", connection);
        if ((bool)(await guard.ExecuteScalarAsync())!)
        {
            throw new InvalidOperationException("lab1 schemoje yra nesusietų lentelių. Migracija sustabdyta.");
        }
        var options = new DbContextOptionsBuilder<ShelterDbContext>()
            .UseNpgsql(connectionString, x => x.MigrationsHistoryTable("__EFMigrationsHistory", "lab1")).Options;
        await using var db = new ShelterDbContext(options);
        await db.Database.MigrateAsync();
        await DatabaseSeed.RunAsync(db, configuration["Seed:Password"] ?? "");
        Console.WriteLine($"Schema: lab1; shelters: {await db.Shelters.CountAsync()}; animals: {await db.Animals.CountAsync()}; applications: {await db.Applications.CountAsync()}; actors: {await db.Actors.CountAsync()}");
        return 0;
    }
}
