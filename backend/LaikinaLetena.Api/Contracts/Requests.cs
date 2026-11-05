using System.ComponentModel.DataAnnotations;

namespace LaikinaLetena.Api.Contracts;

public sealed class ShelterRequest
{
    [Required, StringLength(120, MinimumLength = 2)] public string Name { get; set; } = "";
    [Required, StringLength(2000)] public string Description { get; set; } = "";
    [Required, StringLength(100, MinimumLength = 2)] public string City { get; set; } = "";
    [Required, StringLength(250, MinimumLength = 2)] public string Address { get; set; } = "";
    [Required, EmailAddress, StringLength(254)] public string Email { get; set; } = "";
    [Required, StringLength(30, MinimumLength = 7)] public string Phone { get; set; } = "";
}

public sealed class AnimalRequest : IValidatableObject
{
    [Range(1, long.MaxValue)] public long ShelterId { get; set; }
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [Required, RegularExpression("^(dog|cat|other)$")] public string Species { get; set; } = "other";
    [Required, RegularExpression("^(female|male|unknown)$")] public string Sex { get; set; } = "unknown";
    public DateOnly? BirthDate { get; set; }
    [Required, StringLength(2000)] public string Description { get; set; } = "";
    [StringLength(1000)] public string? PhotoUrl { get; set; }
    public bool AcceptingApplications { get; set; } = true;

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (BirthDate > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            yield return new("Gimimo data negali būti ateityje.", [nameof(BirthDate)]);
        }
        if (PhotoUrl is not null && !(PhotoUrl.StartsWith('/') && !PhotoUrl.StartsWith("//")) &&
            !(Uri.TryCreate(PhotoUrl, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https"))
        {
            yield return new("Nuotraukos adresas turi būti HTTP(S) arba vietinis kelias.", [nameof(PhotoUrl)]);
        }
    }
}

public class ApplicationEditRequest : IValidatableObject
{
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    [Required, StringLength(30, MinimumLength = 7)] public string Phone { get; set; } = "";
    [Required, StringLength(2000, MinimumLength = 5)] public string Conditions { get; set; } = "";

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (StartDate == default || EndDate <= StartDate)
        {
            yield return new("Globos pabaiga turi būti vėlesnė už pradžią.", [nameof(EndDate)]);
        }
    }
}

public sealed class ApplicationCreateRequest : ApplicationEditRequest
{
    [Range(1, long.MaxValue)] public long AnimalId { get; set; }
}

public sealed class DecisionRequest
{
    [Required, RegularExpression("^(approved|rejected|cancelled|completed)$")] public string Status { get; set; } = "";
    [StringLength(2000)] public string? Reason { get; set; }
}

public sealed class LoginRequest
{
    [Required, EmailAddress, StringLength(254)] public string Email { get; set; } = "";
    [Required, StringLength(200)] public string Password { get; set; } = "";
}

public class PageQuery
{
    [Range(1, int.MaxValue)] public int Page { get; set; } = 1;
    [Range(1, 100)] public int PageSize { get; set; } = 20;
}

public sealed class ShelterQuery : PageQuery
{
    [StringLength(100)] public string? Search { get; set; }
    [StringLength(100)] public string? City { get; set; }
}

public sealed class AnimalQuery : PageQuery
{
    [StringLength(100)] public string? Search { get; set; }
    [Range(1, long.MaxValue)] public long? ShelterId { get; set; }
    [RegularExpression("^(dog|cat|other)$")] public string? Species { get; set; }
    [RegularExpression("^(female|male|unknown)$")] public string? Sex { get; set; }
    public bool? AcceptingApplications { get; set; }
}

public sealed class ApplicationQuery : PageQuery
{
    [Range(1, long.MaxValue)] public long? AnimalId { get; set; }
    [Range(1, long.MaxValue)] public long? ShelterId { get; set; }
    [RegularExpression("^(pending|approved|rejected|cancelled|completed)$")] public string? Status { get; set; }
}
