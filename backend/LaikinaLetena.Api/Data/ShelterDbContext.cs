using LaikinaLetena.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace LaikinaLetena.Api.Data;

public sealed class ShelterDbContext(DbContextOptions<ShelterDbContext> options, string schema = "lab1")
    : DbContext(options)
{
    public string Schema { get; } = schema;
    public DbSet<Shelter> Shelters => Set<Shelter>();
    // DbSet leidzia per EF Core sudaryti uzklausas ir keisti atitinkamos lenteles irasus.
    public DbSet<Animal> Animals => Set<Animal>();
    public DbSet<FosterApplication> Applications => Set<FosterApplication>();
    public DbSet<Actor> Actors => Set<Actor>();
    public DbSet<AuthSession> AuthSessions => Set<AuthSession>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<RecoveryCode> RecoveryCodes => Set<RecoveryCode>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema(Schema);
        model.Entity<Shelter>(e =>
        {
            e.ToTable("shelters");
            e.Property(x => x.Name).HasMaxLength(120);
            e.Property(x => x.Description).HasMaxLength(2000);
            e.Property(x => x.City).HasMaxLength(100);
            e.Property(x => x.Address).HasMaxLength(250);
            e.Property(x => x.Email).HasMaxLength(254);
            e.Property(x => x.Phone).HasMaxLength(30);
        });
        model.Entity<Actor>(e =>
        {
            e.ToTable("actors");
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.Name).HasMaxLength(120);
            e.Property(x => x.Email).HasMaxLength(254);
            e.Property(x => x.Role).HasMaxLength(30);
            e.Property(x => x.TwoFactorSecret).HasMaxLength(1000);
            e.Property(x => x.TwoFactorPendingSecret).HasMaxLength(1000);
            e.HasOne(x => x.Shelter).WithMany().HasForeignKey(x => x.ShelterId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<RecoveryCode>(e =>
        {
            e.ToTable("recovery_codes");
            e.Property(x => x.CodeHash).HasMaxLength(32);
            e.HasIndex(x => new { x.ActorId, x.CodeHash }).IsUnique();
            e.HasOne(x => x.Actor).WithMany().HasForeignKey(x => x.ActorId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<AuthSession>(e =>
        {
            e.ToTable("auth_sessions");
            e.Property(x => x.RevokedReason).HasMaxLength(30);
            e.HasIndex(x => x.ActorId);
            e.HasOne(x => x.Actor).WithMany().HasForeignKey(x => x.ActorId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<RefreshToken>(e =>
        {
            e.ToTable("refresh_tokens");
            e.Property(x => x.TokenHash).HasMaxLength(32);
            e.HasIndex(x => x.TokenHash).IsUnique();
            e.HasIndex(x => x.SessionId);
            e.HasOne(x => x.Session).WithMany().HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<Animal>(e =>
        {
            e.ToTable("animals");
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.Species).HasMaxLength(20);
            e.Property(x => x.Sex).HasMaxLength(20);
            e.Property(x => x.Description).HasMaxLength(2000);
            e.Property(x => x.PhotoUrl).HasMaxLength(1000);
            e.HasOne(x => x.Shelter).WithMany(x => x.Animals).HasForeignKey(x => x.ShelterId).OnDelete(DeleteBehavior.Restrict);
            // HasOne + WithMany sudaro 1:N rysi. Restrict neleidzia istrinti naudojamo tevinio iraso.
        });
        model.Entity<FosterApplication>(e =>
        {
            e.ToTable("foster_applications", table =>
            {
                table.HasCheckConstraint("ck_application_dates", "\"EndDate\" > \"StartDate\"");
                table.HasCheckConstraint("ck_application_status", "\"Status\" IN ('pending','approved','rejected','cancelled','completed')");
            });
            e.HasIndex(x => x.AnimalId).IsUnique().HasFilter("\"Status\" = 'approved'")
                .HasDatabaseName("ux_one_approved_application");
            // DB papildomai saugo taisykle: tam paciam gyvunui tik viena patvirtinta paraiska.
            e.Property(x => x.Phone).HasMaxLength(30);
            e.Property(x => x.Conditions).HasMaxLength(2000);
            e.Property(x => x.Status).HasMaxLength(20);
            e.Property(x => x.DecisionNote).HasMaxLength(2000);
            // Antras 1:N rysys uzbaigia grandine Shelter -> Animal -> FosterApplication.
            e.HasOne(x => x.Animal).WithMany().HasForeignKey(x => x.AnimalId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Applicant).WithMany().HasForeignKey(x => x.ApplicantId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // Sukurimo ir atnaujinimo laikas uzpildomas cia, todel klientui jo siusti nereikia.
        var now = DateTimeOffset.UtcNow;
        foreach (var entry in ChangeTracker.Entries<Entity>())
        {
            if (entry.State == EntityState.Added) { entry.Entity.CreatedAt = now; }
            if (entry.State is EntityState.Added or EntityState.Modified) { entry.Entity.UpdatedAt = now; }
        }
        return base.SaveChangesAsync(cancellationToken);
    }
}

public sealed class SchemaModelCacheKeyFactory : IModelCacheKeyFactory
{
    public object Create(DbContext context, bool designTime) =>
        context is ShelterDbContext db ? (context.GetType(), db.Schema, designTime) : (object)(context.GetType(), designTime);
}
