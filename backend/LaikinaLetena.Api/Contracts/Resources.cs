using LaikinaLetena.Api.Models;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace LaikinaLetena.Api.Contracts;

public sealed record ShelterSummary(long Id, string Name, string City);
// Resource DTO apibrezia, kas iseina i JSON. DB esybiu klientui tiesiogiai neatiduodame.
public sealed record ShelterResource(long Id, string Name, string Description, string City, string Address,
    string Email, string Phone, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, Dictionary<string, string> Links);
public sealed record AnimalResource(long Id, long ShelterId, string Name, string Species, string Sex, DateOnly? BirthDate,
    // Gyvuno atsakyme yra ir ShelterSummary: tai resursas is dvieju esybiu.
    string Description, string? PhotoUrl, bool AcceptingApplications, ShelterSummary Shelter,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, Dictionary<string, string> Links);
public sealed record ApplicationResource(long Id, long AnimalId, long ApplicantId, DateOnly StartDate, DateOnly EndDate,
    string Phone, string Conditions, string Status, string? DecisionNote,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, Dictionary<string, string> Links);
public sealed record UserResource(long Id, string Name, string Email, string Role, long? ShelterId, bool TwoFactorEnabled,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, Dictionary<string, string> Links);
public sealed record TokenResponse(string AccessToken, string TokenType, DateTimeOffset ExpiresAt,
    string RefreshToken, DateTimeOffset RefreshTokenExpiresAt);
public sealed record TwoFactorSetupResponse(string Secret, string OtpauthUri, string Algorithm, int Digits, int Period);
public sealed record RecoveryCodesResponse(IReadOnlyList<string> RecoveryCodes);
public sealed record PageResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount, int TotalPages,
    Dictionary<string, string> Links);

public static class Resources
{
    // links pateikia adresus, kur gauti pati irasa ir susijusius resursus: esmine hypermedia.
    public static ShelterResource Shelter(Shelter x) => new(x.Id, x.Name, x.Description, x.City, x.Address, x.Email, x.Phone,
        x.CreatedAt, x.UpdatedAt, new() { ["self"] = $"/api/shelters/{x.Id}", ["animals"] = $"/api/shelters/{x.Id}/animals" });
    public static AnimalResource Animal(Animal x) => new(x.Id, x.ShelterId, x.Name, x.Species, x.Sex, x.BirthDate,
        x.Description, x.PhotoUrl, x.AcceptingApplications, new(x.Shelter.Id, x.Shelter.Name, x.Shelter.City),
        x.CreatedAt, x.UpdatedAt, new()
        {
            ["self"] = $"/api/animals/{x.Id}",
            ["shelter"] = $"/api/shelters/{x.ShelterId}",
            ["applications"] = $"/api/shelters/{x.ShelterId}/animals/{x.Id}/foster-applications"
        });
    public static ApplicationResource Application(FosterApplication x) => new(x.Id, x.AnimalId, x.ApplicantId, x.StartDate,
        x.EndDate, x.Phone, x.Conditions, x.Status, x.DecisionNote, x.CreatedAt, x.UpdatedAt,
        new() { ["self"] = $"/api/foster-applications/{x.Id}", ["animal"] = $"/api/animals/{x.AnimalId}", ["status"] = $"/api/foster-applications/{x.Id}/status" });

    // PasswordHash and sessions are never part of a user resource.
    public static UserResource Me(Actor x) => new(x.Id, x.Name, x.Email, x.Role, x.ShelterId, x.TwoFactorEnabled, x.CreatedAt, x.UpdatedAt,
        UserLinks(x, "/api/auth/me"));
    public static UserResource User(Actor x) => new(x.Id, x.Name, x.Email, x.Role, x.ShelterId, x.TwoFactorEnabled, x.CreatedAt, x.UpdatedAt,
        UserLinks(x, null));

    private static Dictionary<string, string> UserLinks(Actor x, string? self)
    {
        var links = new Dictionary<string, string>();
        // The own profile links to itself; the administrator view links to the role assignment action.
        if (self is not null) { links["self"] = self; } else { links["role"] = $"/api/users/{x.Id}/role"; }
        if (x.ShelterId is long shelterId) { links["shelter"] = $"/api/shelters/{shelterId}"; }
        return links;
    }

    public static async Task<PageResult<TResource>> PageAsync<TEntity, TResource>(IQueryable<TEntity> query,
        PageQuery page, HttpRequest request, Func<TEntity, TResource> map, CancellationToken ct)
    {
        // Filtrai ir rikiavimas jau sudeti servise. DB grazina tik prasoma puslapi, ne visa sarasa.
        var count = await query.CountAsync(ct);
        var totalPages = (int)Math.Ceiling(count / (double)page.PageSize);
        var offset = (long)(page.Page - 1) * page.PageSize;
        var items = offset >= count ? [] : await query.Skip((int)offset).Take(page.PageSize).ToListAsync(ct);
        // Skip praleidzia ankstesnius irasus, Take apriboja grazinamu irasu kieki.
        string Link(int number)
        {
            // Puslapio nuorodoje issaugomi filtrai, kad next nepamestu, pvz., pasirinktos rusies.
            var values = request.Query.ToDictionary(x => x.Key, x => (string?)x.Value.ToString(), StringComparer.OrdinalIgnoreCase);
            values["page"] = number.ToString(System.Globalization.CultureInfo.InvariantCulture);
            values["pageSize"] = page.PageSize.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return QueryHelpers.AddQueryString(request.Path, values);
        }
        var links = new Dictionary<string, string> { ["self"] = Link(page.Page), ["first"] = Link(1), ["last"] = Link(Math.Max(1, totalPages)) };
        if (page.Page > 1 && count > 0) { links["previous"] = Link(Math.Min(page.Page - 1, Math.Max(1, totalPages))); }
        if (page.Page < totalPages) { links["next"] = Link(page.Page + 1); }
        return new(items.Select(map).ToArray(), page.Page, page.PageSize, count, totalPages, links);
    }
}
