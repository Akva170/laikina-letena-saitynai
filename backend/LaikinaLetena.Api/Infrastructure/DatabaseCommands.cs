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
        if (!initialize) { return 0; }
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
