using LaikinaLetena.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LaikinaLetena.Api.Data;

public static class DatabaseSeed
{
    public static async Task RunAsync(ShelterDbContext db, string password, CancellationToken ct = default)
    {
        if (password.Length < 12) { throw new InvalidOperationException("Seed:Password turi būti bent 12 simbolių."); }
        if (await db.Actors.AnyAsync(ct)) { return; }
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var cities = new[] { "Kaunas", "Vilnius", "Klaipėda", "Šiauliai", "Panevėžys" };
        var shelters = cities.Select((city, i) => new Shelter
        {
            Name = $"{city} globos namai",
            Description = $"Laikinos globos galimybės {city} regione.",
            City = city,
            Address = $"Parko g. {i + 1}",
            Email = $"shelter{i + 1}@example.test",
            Phone = $"+3706001000{i}"
        }).ToArray();
        db.Shelters.AddRange(shelters);
        await db.SaveChangesAsync(ct);
        var actors = new[]
        {
            new Actor { Name = "Sistemos administratorius", Email = "admin@example.test", Role = Roles.Administrator },
            new Actor { Name = "Kauno darbuotojas", Email = "kaunas@example.test", Role = Roles.Staff, ShelterId = shelters[0].Id },
            new Actor { Name = "Vilniaus darbuotojas", Email = "vilnius@example.test", Role = Roles.Staff, ShelterId = shelters[1].Id },
            new Actor { Name = "Pirmas globėjas", Email = "caregiver1@example.test" },
            new Actor { Name = "Antras globėjas", Email = "caregiver2@example.test" }
        };
        var hasher = new PasswordHasher<Actor>();
        foreach (var actor in actors) { actor.PasswordHash = hasher.HashPassword(actor, password); }
        db.Actors.AddRange(actors);
        await db.SaveChangesAsync(ct);
        var names = new[] { "Amsis", "Murka", "Rikis", "Pupa", "Mėta", "Tobis", "Luna", "Bulis", "Snaigė", "Dūmas" };
        var animals = names.Select((name, i) => new Animal
        {
            ShelterId = shelters[i / 2].Id,
            Name = name,
            Species = i % 2 == 0 ? "dog" : "cat",
            Sex = i % 2 == 0 ? "male" : "female",
            BirthDate = new DateOnly(2023, 3, i + 1),
            Description = $"{name} ieško ramios laikinos globos aplinkos.",
            PhotoUrl = $"/images/animal-{i + 1}.jpg"
        }).ToArray();
        db.Animals.AddRange(animals);
        await db.SaveChangesAsync(ct);
        var start = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);
        db.Applications.AddRange(Enumerable.Range(0, 5).Select(i => new FosterApplication
        {
            AnimalId = animals[i * 2].Id,
            ApplicantId = actors[3 + i % 2].Id,
            StartDate = start,
            EndDate = start.AddDays(14),
            Phone = $"+3706002000{i}",
            Conditions = "Rami namų aplinka, kasdienė priežiūra ir galimybė reguliariai pasivaikščioti."
        }));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }
}
