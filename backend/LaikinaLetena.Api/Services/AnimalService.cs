using System.Text.Json;
using LaikinaLetena.Api.Contracts;
using LaikinaLetena.Api.Data;
using LaikinaLetena.Api.Infrastructure;
using LaikinaLetena.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LaikinaLetena.Api.Services;

public sealed class AnimalService(ShelterDbContext db, CurrentActor current)
{
    public async Task<PageResult<AnimalResource>> ListAsync(AnimalQuery filter, HttpRequest request, CancellationToken ct, long? shelterId = null)
    {
        RequestBodies.Validate(filter);
        if (shelterId.HasValue)
        {
            RequestBodies.Positive(shelterId.Value);
            if (!await db.Shelters.AnyAsync(x => x.Id == shelterId, ct)) { throw ApiException.Missing(); }
        }
        var query = db.Animals.AsNoTracking().Include(x => x.Shelter).AsQueryable();
        // Include uzkrauna ir prieglauda, kurios duomenys patenka i sudetini AnimalResource.
        if (shelterId.HasValue) { query = query.Where(x => x.ShelterId == shelterId); }
        if (filter.ShelterId.HasValue) { query = query.Where(x => x.ShelterId == filter.ShelterId); }
        if (filter.Species is not null) { query = query.Where(x => x.Species == filter.Species); }
        if (filter.Sex is not null) { query = query.Where(x => x.Sex == filter.Sex); }
        if (filter.AcceptingApplications.HasValue) { query = query.Where(x => x.AcceptingApplications == filter.AcceptingApplications); }
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToLowerInvariant();
            query = query.Where(x => x.Name.ToLower().Contains(search) || x.Description.ToLower().Contains(search));
        }
        return await Resources.PageAsync(query.OrderBy(x => x.Id), filter, request, Resources.Animal, ct);
    }

    public async Task<AnimalResource> GetAsync(long id, CancellationToken ct)
    {
        RequestBodies.Positive(id);
        var animal = await db.Animals.AsNoTracking().Include(x => x.Shelter).SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw ApiException.Missing();
        return Resources.Animal(animal);
    }

    public async Task<AnimalResource> CreateAsync(AnimalRequest request, CancellationToken ct)
    {
        var actor = await current.RequireAsync(ct);
        CurrentActor.ManageShelter(actor, request.ShelterId);
        RequestBodies.Validate(request);
        var shelter = await db.Shelters.FindAsync([request.ShelterId], ct) ?? throw ApiException.Missing();
        var animal = new Animal { ShelterId = shelter.Id, Shelter = shelter };
        Apply(animal, request);
        db.Animals.Add(animal);
        await db.SaveChangesAsync(ct);
        return Resources.Animal(animal);
    }

    public async Task<AnimalResource> PatchAsync(long id, JsonElement patch, CancellationToken ct)
    {
        var actor = await current.RequireAsync(ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var animal = await RowLocks.AnimalAsync(db, id, ct);
        CurrentActor.ManageShelter(actor, animal.ShelterId);
        var request = RequestBodies.Merge(new AnimalRequest
        {
            ShelterId = animal.ShelterId,
            Name = animal.Name,
            Species = animal.Species,
            Sex = animal.Sex,
            BirthDate = animal.BirthDate,
            Description = animal.Description,
            PhotoUrl = animal.PhotoUrl,
            AcceptingApplications = animal.AcceptingApplications
        }, patch, "name", "species", "sex", "birthDate", "description", "photoUrl", "acceptingApplications");
        // shelterId cia nekeiciamas: PATCH neturi perkelti gyvuno i kita prieglauda.
        if (request.AcceptingApplications && await db.Applications.AnyAsync(x => x.AnimalId == id && x.Status == ApplicationStatuses.Approved, ct))
        {
            throw ApiException.Conflict("Galiojanti patvirtinta globa neleidžia atidaryti paraiškų priėmimo.");
        }
        Apply(animal, request);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        await db.Entry(animal).Reference(x => x.Shelter).LoadAsync(ct);
        return Resources.Animal(animal);
    }

    public async Task DeleteAsync(long id, CancellationToken ct)
    {
        var actor = await current.RequireAsync(ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var animal = await RowLocks.AnimalAsync(db, id, ct);
        CurrentActor.ManageShelter(actor, animal.ShelterId);
        if (await db.Applications.AnyAsync(x => x.AnimalId == id, ct)) { throw ApiException.Conflict("Gyvūnas turi globos paraiškų."); }
        db.Animals.Remove(animal);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private static void Apply(Animal animal, AnimalRequest request)
    {
        animal.Name = request.Name; animal.Species = request.Species; animal.Sex = request.Sex;
        animal.BirthDate = request.BirthDate; animal.Description = request.Description; animal.PhotoUrl = request.PhotoUrl;
        animal.AcceptingApplications = request.AcceptingApplications;
    }
}
