using LaikinaLetena.Api.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace LaikinaLetena.Api.Tests;

public sealed class DatabaseTests : IAsyncLifetime
{
    private readonly PostgresSchema database = new();
    public Task InitializeAsync() => database.InitializeAsync();
    public Task DisposeAsync() => database.DisposeAsync();

    [Fact]
    public async Task Migrations_are_recorded_in_order_in_an_isolated_schema()
    {
        await using var db = database.OpenContext();
        Assert.Equal(["20261105145322_InitialSchema", MigrationId("AddAuthSessions"), MigrationId("AddTwoFactor")], await db.Database.GetAppliedMigrationsAsync());
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
    }

    private static string MigrationId(string name) =>
        typeof(LaikinaLetena.Api.Data.ShelterDbContext).Assembly.GetTypes()
            .Select(x => x.GetCustomAttributes(typeof(Microsoft.EntityFrameworkCore.Migrations.MigrationAttribute), false).OfType<Microsoft.EntityFrameworkCore.Migrations.MigrationAttribute>().SingleOrDefault()?.Id)
            .Single(x => x is not null && x.EndsWith("_" + name, StringComparison.Ordinal))!;

    [Fact]
    public async Task Seed_has_meaningful_domain_data_and_is_repeatable()
    {
        await using var db = database.OpenContext();
        Assert.Equal(5, await db.Shelters.CountAsync());
        Assert.Equal(10, await db.Animals.CountAsync());
        Assert.Equal(5, await db.Applications.CountAsync());
        Assert.All(await db.Shelters.ToListAsync(), x => Assert.NotEmpty(x.Description));
        await LaikinaLetena.Api.Data.DatabaseSeed.RunAsync(db, database.Password);
        Assert.Equal(5, await db.Applications.CountAsync());
    }

    [Fact]
    public async Task PostgreSQL_rejects_a_second_approved_application_for_an_animal()
    {
        await using var db = database.OpenContext();
        var animal = await db.Animals.OrderBy(x => x.Id).LastAsync();
        var actor = await db.Actors.FirstAsync(x => x.Role == Roles.Caregiver);
        var start = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);
        var first = new FosterApplication { AnimalId = animal.Id, ApplicantId = actor.Id, Phone = "+37060012345", Conditions = "Tinkama namų aplinka.", StartDate = start, EndDate = start.AddDays(3), Status = "approved" };
        db.Applications.Add(first);
        await db.SaveChangesAsync();
        db.Applications.Add(new FosterApplication { AnimalId = animal.Id, ApplicantId = actor.Id, Phone = "+37060012345", Conditions = "Kita tinkama aplinka.", StartDate = start, EndDate = start.AddDays(3), Status = "approved" });
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Equal(PostgresErrorCodes.UniqueViolation, ((PostgresException)error.InnerException!).SqlState);
    }
}
