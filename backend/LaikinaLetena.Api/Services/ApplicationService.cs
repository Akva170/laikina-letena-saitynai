using System.Text.Json;
using LaikinaLetena.Api.Contracts;
using LaikinaLetena.Api.Data;
using LaikinaLetena.Api.Infrastructure;
using LaikinaLetena.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LaikinaLetena.Api.Services;

public sealed class ApplicationService(ShelterDbContext db, CurrentActor current)
{
    public async Task<PageResult<ApplicationResource>> ListAsync(ApplicationQuery filter, HttpRequest request,
        CancellationToken ct, long? shelterId = null, long? animalId = null)
    {
        var actor = await current.RequireAsync(ct);
        RequestBodies.Validate(filter);
        if (shelterId.HasValue && animalId.HasValue) { await CheckHierarchyAsync(shelterId.Value, animalId.Value, ct); }
        var query = db.Applications.AsNoTracking().AsQueryable();
        // Pirmiausia apribojama matoma apimtis pagal role, tik tada taikomi papildomi filtrai ir puslapiai.
        if (actor.Role == Roles.Caregiver) { query = query.Where(x => x.ApplicantId == actor.Id); }
        else if (actor.Role == Roles.Staff) { query = query.Where(x => x.Animal.ShelterId == actor.ShelterId); }
        else if (actor.Role != Roles.Administrator) { throw ApiException.Forbidden(); }
        if (shelterId.HasValue) { query = query.Where(x => x.Animal.ShelterId == shelterId); }
        if (animalId.HasValue) { query = query.Where(x => x.AnimalId == animalId); }
        if (filter.ShelterId.HasValue) { query = query.Where(x => x.Animal.ShelterId == filter.ShelterId); }
        if (filter.AnimalId.HasValue) { query = query.Where(x => x.AnimalId == filter.AnimalId); }
        if (filter.Status is not null) { query = query.Where(x => x.Status == filter.Status); }
        return await Resources.PageAsync(query.OrderBy(x => x.Id), filter, request, Resources.Application, ct);
    }

    public async Task<ApplicationResource> GetAsync(long id, CancellationToken ct, long? shelterId = null, long? animalId = null)
    {
        var actor = await current.RequireAsync(ct);
        RequestBodies.Positive(id);
        if (shelterId.HasValue && animalId.HasValue) { await CheckHierarchyAsync(shelterId.Value, animalId.Value, ct); }
        var application = await db.Applications.AsNoTracking().Include(x => x.Animal).SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw ApiException.Missing();
        if (animalId.HasValue && application.AnimalId != animalId) { throw ApiException.Missing(); }
        // Net ir egzistuojanti paraiska po svetimo gyvuno URL turi grazinti 404.
        CanRead(actor, application);
        return Resources.Application(application);
    }

    public async Task<ApplicationResource> CreateAsync(ApplicationCreateRequest request, CancellationToken ct)
    {
        var actor = await current.RequireAsync(ct);
        if (actor.Role != Roles.Caregiver) { throw ApiException.Forbidden(); }
        // Paraiska kuria globejas. Administratorius ja gali valdyti, bet sio POST neatlieka.
        RequestBodies.Validate(request);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var animal = await RowLocks.AnimalAsync(db, request.AnimalId, ct);
        // Uzraktas suderina vienalaiki paraiskos pateikima su globos patvirtinimu.
        if (!animal.AcceptingApplications || await db.Applications.AnyAsync(x => x.AnimalId == animal.Id && x.Status == ApplicationStatuses.Approved, ct))
        {
            throw ApiException.Conflict("Šiam gyvūnui naujos paraiškos nepriimamos.");
        }
        var application = new FosterApplication { AnimalId = animal.Id, ApplicantId = actor.Id };
        Apply(application, request);
        db.Applications.Add(application);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Resources.Application(application);
    }

    public async Task<ApplicationResource> PatchAsync(long id, JsonElement patch, CancellationToken ct)
    {
        var actor = await current.RequireAsync(ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var application = await LockAsync(id, ct);
        if (actor.Role != Roles.Administrator && !(actor.Role == Roles.Caregiver && actor.Id == application.ApplicantId))
        {
            throw ApiException.Forbidden();
        }
        if (application.Status != ApplicationStatuses.Pending) { throw ApiException.Conflict("Redaguojama tik laukianti paraiška."); }
        var request = RequestBodies.Merge(new ApplicationEditRequest
        {
            StartDate = application.StartDate,
            EndDate = application.EndDate,
            Phone = application.Phone,
            Conditions = application.Conditions
        }, patch, "startDate", "endDate", "phone", "conditions");
        // Paprastas redagavimas nekeicia savininko, gyvuno ar darbuotojo sprendimo.
        Apply(application, request);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Resources.Application(application);
    }

    public async Task<ApplicationResource> DecideAsync(long id, DecisionRequest request, CancellationToken ct)
    {
        var actor = await current.RequireAsync(ct);
        RequestBodies.Validate(request);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var application = await LockAsync(id, ct);
        CurrentActor.ManageShelter(actor, application.Animal.ShelterId);
        var allowed = (application.Status, request.Status) switch
        {
            (ApplicationStatuses.Pending, ApplicationStatuses.Approved or ApplicationStatuses.Rejected) => true,
            (ApplicationStatuses.Approved, ApplicationStatuses.Cancelled or ApplicationStatuses.Completed) => true,
            _ => false
        };
        // Leidziami tik sie busenu perejimai, o ne bet koks pateiktas statusas.
        if (!allowed) { throw ApiException.Conflict("Toks paraiškos būsenos perėjimas negalimas."); }
        if (request.Status is ApplicationStatuses.Rejected or ApplicationStatuses.Cancelled && string.IsNullOrWhiteSpace(request.Reason))
        {
            throw ApiException.Invalid("Atmetant arba atšaukiant būtina priežastis.");
        }
        if (request.Status == ApplicationStatuses.Approved)
        {
            if (await db.Applications.AnyAsync(x => x.AnimalId == application.AnimalId && x.Status == ApplicationStatuses.Approved, ct))
            {
                throw ApiException.Conflict("Gyvūnas jau turi galiojančią patvirtintą globą.");
            }
            application.Animal.AcceptingApplications = false;
        }
        application.Status = request.Status;
        application.DecisionNote = request.Reason;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Resources.Application(application);
    }

    public async Task DeleteAsync(long id, CancellationToken ct)
    {
        var actor = await current.RequireAsync(ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var application = await LockAsync(id, ct);
        if (actor.Role == Roles.Administrator)
        {
            if (application.Status == ApplicationStatuses.Approved) { throw ApiException.Conflict("Pirmiausia globa turi būti atšaukta arba užbaigta."); }
        }
        else
        {
            if (actor.Role != Roles.Caregiver || actor.Id != application.ApplicantId) { throw ApiException.Forbidden(); }
            if (application.Status != ApplicationStatuses.Pending) { throw ApiException.Conflict("Šalinama tik laukianti paraiška."); }
        }
        db.Applications.Remove(application);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private async Task<FosterApplication> LockAsync(long id, CancellationToken ct)
    {
        RequestBodies.Positive(id);
        var animalId = await db.Applications.Where(x => x.Id == id).Select(x => (long?)x.AnimalId).SingleOrDefaultAsync(ct)
            ?? throw ApiException.Missing();
        var animal = await RowLocks.AnimalAsync(db, animalId, ct);
        var application = await db.Applications.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw ApiException.Missing();
        application.Animal = animal;
        return application;
    }

    private async Task CheckHierarchyAsync(long shelterId, long animalId, CancellationToken ct)
    {
        // Tikrinami abu ID kartu. Tikras gyvunas kitoje prieglaudoje sito patikrinimo nepraeina.
        RequestBodies.Positive(shelterId); RequestBodies.Positive(animalId);
        if (!await db.Animals.AnyAsync(x => x.Id == animalId && x.ShelterId == shelterId, ct)) { throw ApiException.Missing(); }
    }

    private static void CanRead(Actor actor, FosterApplication application)
    {
        if (actor.Role == Roles.Caregiver && actor.Id == application.ApplicantId) { return; }
        CurrentActor.ManageShelter(actor, application.Animal.ShelterId);
    }

    private static void Apply(FosterApplication application, ApplicationEditRequest request)
    {
        application.StartDate = request.StartDate; application.EndDate = request.EndDate;
        application.Phone = request.Phone; application.Conditions = request.Conditions;
    }
}
