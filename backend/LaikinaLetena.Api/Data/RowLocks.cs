using LaikinaLetena.Api.Infrastructure;
using LaikinaLetena.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LaikinaLetena.Api.Data;

public static class RowLocks
{
    // FOR UPDATE uzrakina konkrecia eilute transakcijos metu, kad lygiagretus veiksmai nesusikirstu.
    // ID perduodamas kaip SQL parametras, o ne iklijuojamas i SQL teksta.
    public static async Task<Shelter> ShelterAsync(ShelterDbContext db, long id, CancellationToken ct)
    {
        RequestBodies.Positive(id);
        var schema = db.Schema.Replace("\"", "\"\"", StringComparison.Ordinal);
#pragma warning disable EF1002 // Escaped identifier from configuration; id remains a bound SQL parameter.
        var rows = await db.Shelters.FromSqlRaw($"SELECT * FROM \"{schema}\".\"shelters\" WHERE \"Id\" = {{0}} FOR UPDATE", id).ToListAsync(ct);
#pragma warning restore EF1002
        return rows.SingleOrDefault() ?? throw ApiException.Missing();
    }

    public static async Task<Actor> ActorAsync(ShelterDbContext db, long id, CancellationToken ct)
    {
        RequestBodies.Positive(id);
        var schema = db.Schema.Replace("\"", "\"\"", StringComparison.Ordinal);
#pragma warning disable EF1002 // Escaped identifier from configuration; id remains a bound SQL parameter.
        var rows = await db.Actors.FromSqlRaw($"SELECT * FROM \"{schema}\".\"actors\" WHERE \"Id\" = {{0}} FOR UPDATE", id).ToListAsync(ct);
#pragma warning restore EF1002
        return rows.SingleOrDefault() ?? throw ApiException.Missing();
    }

    // Serializes refresh, reuse detection and logout of one session.
    public static async Task<AuthSession?> SessionAsync(ShelterDbContext db, Guid id, CancellationToken ct)
    {
        var schema = db.Schema.Replace("\"", "\"\"", StringComparison.Ordinal);
#pragma warning disable EF1002 // Escaped identifier from configuration; id remains a bound SQL parameter.
        var rows = await db.AuthSessions.FromSqlRaw($"SELECT * FROM \"{schema}\".\"auth_sessions\" WHERE \"Id\" = {{0}} FOR UPDATE", id)
            .AsNoTracking().ToListAsync(ct);
#pragma warning restore EF1002
        return rows.SingleOrDefault();
    }

    public static async Task<Animal> AnimalAsync(ShelterDbContext db, long id, CancellationToken ct)
    {
        RequestBodies.Positive(id);
        // Schema is selected by application/test configuration, never by an HTTP parameter.
        var schema = db.Schema.Replace("\"", "\"\"", StringComparison.Ordinal);
#pragma warning disable EF1002 // Escaped identifier from configuration; id remains a bound SQL parameter.
        var rows = await db.Animals.FromSqlRaw($"SELECT * FROM \"{schema}\".\"animals\" WHERE \"Id\" = {{0}} FOR UPDATE", id).ToListAsync(ct);
#pragma warning restore EF1002
        return rows.SingleOrDefault() ?? throw ApiException.Missing();
    }
}
