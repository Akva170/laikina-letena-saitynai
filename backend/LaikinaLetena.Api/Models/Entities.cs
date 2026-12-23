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
    // Pirmas dalykines srities objektas. Viena prieglauda turi daug gyvunu.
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
    // Paskyra reikalinga prisijungimui, bet ji neiskaiciuojama i tris hierarchijos objektus.
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Role { get; set; } = Roles.Caregiver;
    public string PasswordHash { get; set; } = "";
    public long? ShelterId { get; set; }
    public Shelter? Shelter { get; set; }

    // Optional TOTP second factor. Secrets are stored encrypted with ASP.NET Core Data Protection.
    public bool TwoFactorEnabled { get; set; }
    public string? TwoFactorSecret { get; set; }
    public string? TwoFactorPendingSecret { get; set; }
    // Last accepted TOTP time step: a code is accepted once, never again (replay protection).
    public long? TwoFactorLastStep { get; set; }
    public int TwoFactorFailures { get; set; }
    public DateTimeOffset? TwoFactorLockedUntil { get; set; }
}

// Single-use 2FA fallback code; only its SHA-256 hash is stored.
public sealed class RecoveryCode
{
    public long Id { get; set; }
    public long ActorId { get; set; }
    public Actor Actor { get; set; } = null!;
    public byte[] CodeHash { get; set; } = [];
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UsedAt { get; set; }
}

// One login on one client. Revoking it invalidates its refresh-token chain and every access JWT carrying its sid.
public sealed class AuthSession
{
    public Guid Id { get; set; }
    public long ActorId { get; set; }
    public Actor Actor { get; set; } = null!;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public string? RevokedReason { get; set; }
}

public static class RevocationReasons
{
    public const string Logout = "logout";
    public const string Reuse = "refreshReuse";
    public const string RoleChange = "roleChange";
    public const string TwoFactorEnabled = "twoFactorEnabled";
}

// Only the SHA-256 hash of the opaque refresh token is stored.
public sealed class RefreshToken
{
    public long Id { get; set; }
    public Guid SessionId { get; set; }
    public AuthSession Session { get; set; } = null!;
    public byte[] TokenHash { get; set; } = [];
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? UsedAt { get; set; }
}

public sealed class Animal : Entity
{
    // Antras objektas. ShelterId yra nuoroda i prieglauda duomenu bazeje.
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
    // Trecias objektas. AnimalId sieja su gyvunu, ApplicantId nurodo paraiskos savininka.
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
