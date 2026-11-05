namespace LaikinaLetena.Api.Models;

public abstract class Entity
{
    public long Id { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public static class Roles
{
    public const string Administrator = "administrator";
    public const string Staff = "shelterStaff";
    public const string Caregiver = "caregiver";
}

public static class ApplicationStatuses
{
    public const string Pending = "pending";
    public const string Approved = "approved";
    public const string Rejected = "rejected";
    public const string Cancelled = "cancelled";
    public const string Completed = "completed";
}

public sealed class Shelter : Entity
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string City { get; set; } = "";
    public string Address { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public ICollection<Animal> Animals { get; set; } = [];
}

public sealed class Actor : Entity
{
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Role { get; set; } = Roles.Caregiver;
    public string PasswordHash { get; set; } = "";
    public long? ShelterId { get; set; }
    public Shelter? Shelter { get; set; }
}

public sealed class Animal : Entity
{
    public long ShelterId { get; set; }
    public Shelter Shelter { get; set; } = null!;
    public string Name { get; set; } = "";
    public string Species { get; set; } = "other";
    public string Sex { get; set; } = "unknown";
    public DateOnly? BirthDate { get; set; }
    public string Description { get; set; } = "";
    public string? PhotoUrl { get; set; }
    public bool AcceptingApplications { get; set; } = true;
}

public sealed class FosterApplication : Entity
{
    public long AnimalId { get; set; }
    public Animal Animal { get; set; } = null!;
    public long ApplicantId { get; set; }
    public Actor Applicant { get; set; } = null!;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public string Phone { get; set; } = "";
    public string Conditions { get; set; } = "";
    public string Status { get; set; } = ApplicationStatuses.Pending;
    public string? DecisionNote { get; set; }
}
