using System.Text.Json;
using LaikinaLetena.Api.Contracts;
using LaikinaLetena.Api.Data;
using LaikinaLetena.Api.Infrastructure;
using LaikinaLetena.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LaikinaLetena.Api.Services;

public sealed class ShelterService(ShelterDbContext db, CurrentActor current)
{
    public Task<PageResult<ShelterResource>> ListAsync(ShelterQuery filter, HttpRequest request, CancellationToken ct)
    {
        RequestBodies.Validate(filter);
        var query = db.Shelters.AsNoTracking();
        // Kol kas sudaroma uzklausa. Where filtrai sujungiami AND ir vykdomi duomenu bazeje.
        if (!string.IsNullOrWhiteSpace(filter.City))
        {
            var city = filter.City.Trim().ToLowerInvariant();
            query = query.Where(x => x.City.ToLower() == city);
        }
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToLowerInvariant();
            query = query.Where(x => x.Name.ToLower().Contains(search) || x.Description.ToLower().Contains(search));
        }
        return Resources.PageAsync(query.OrderBy(x => x.Id), filter, request, Resources.Shelter, ct);
    }

    public async Task<ShelterResource> GetAsync(long id, CancellationToken ct) => Resources.Shelter(await FindAsync(id, ct));

    public async Task<ShelterResource> CreateAsync(ShelterRequest request, CancellationToken ct)
    {
        CurrentActor.Administrator(await current.RequireAsync(ct));
        RequestBodies.Validate(request);
        var shelter = new Shelter();
        Apply(shelter, request);
        db.Shelters.Add(shelter);
        // Add pazymi nauja irasa, o SaveChangesAsync realiai ji issaugo DB.
        await db.SaveChangesAsync(ct);
        return Resources.Shelter(shelter);
    }

    public async Task<ShelterResource> PatchAsync(long id, JsonElement patch, CancellationToken ct)
    {
        var actor = await current.RequireAsync(ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var shelter = await RowLocks.ShelterAsync(db, id, ct);
        CurrentActor.ManageShelter(actor, shelter.Id);
        var request = RequestBodies.Merge(new ShelterRequest
        {
            Name = shelter.Name,
            Description = shelter.Description,
            City = shelter.City,
            Address = shelter.Address,
            Email = shelter.Email,
            Phone = shelter.Phone
        }, patch, "name", "description", "city", "address", "email", "phone");
        Apply(shelter, request);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Resources.Shelter(shelter);
    }

    public async Task DeleteAsync(long id, CancellationToken ct)
    {
        CurrentActor.Administrator(await current.RequireAsync(ct));
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var shelter = await RowLocks.ShelterAsync(db, id, ct);
        if (await db.Animals.AnyAsync(x => x.ShelterId == id, ct) || await db.Actors.AnyAsync(x => x.ShelterId == id, ct))
        {
            // Susijusiu irasu neprarandame tyliai: toks salinimas yra 409 konfliktas.
            throw ApiException.Conflict("Prieglauda turi gyvūnų arba darbuotojų.");
        }
        db.Shelters.Remove(shelter);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private async Task<Shelter> FindAsync(long id, CancellationToken ct)
    {
        RequestBodies.Positive(id);
        return await db.Shelters.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw ApiException.Missing();
    }

    private static void Apply(Shelter shelter, ShelterRequest request)
    {
        shelter.Name = request.Name; shelter.Description = request.Description; shelter.City = request.City;
        shelter.Address = request.Address; shelter.Email = request.Email; shelter.Phone = request.Phone;
    }
}
