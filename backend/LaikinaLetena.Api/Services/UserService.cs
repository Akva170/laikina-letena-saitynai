using LaikinaLetena.Api.Contracts;
using LaikinaLetena.Api.Data;
using LaikinaLetena.Api.Infrastructure;
using LaikinaLetena.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LaikinaLetena.Api.Services;

public sealed class UserService(ShelterDbContext db, CurrentActor current, AuthService auth)
{
    public async Task<PageResult<UserResource>> ListAsync(UserQuery filter, HttpRequest request, CancellationToken ct)
    {
        CurrentActor.Administrator(await current.RequireAsync(ct));
        RequestBodies.Validate(filter);
        var query = db.Actors.AsNoTracking();
        if (filter.Role is not null) { query = query.Where(x => x.Role == filter.Role); }
        if (filter.ShelterId is long shelterId) { query = query.Where(x => x.ShelterId == shelterId); }
        return await Resources.PageAsync(query.OrderBy(x => x.Id), filter, request, Resources.User, ct);
    }

    public async Task<UserResource> AssignRoleAsync(long id, RoleAssignmentRequest request, CancellationToken ct)
    {
        var administrator = await current.RequireAsync(ct);
        CurrentActor.Administrator(administrator);
        RequestBodies.Validate(request);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var target = await RowLocks.ActorAsync(db, id, ct);
        if (target.Id == administrator.Id)
        {
            // Prevents an administrator from removing the last administrative access by accident.
            throw ApiException.Conflict("Administratorius negali keisti savo rolės.");
        }
        if (request.ShelterId is long shelterId)
        {
            // Locked like shelter deletion, so a staff assignment cannot race with removing that shelter.
            await RowLocks.ShelterAsync(db, shelterId, ct);
        }
        var changed = target.Role != request.Role || target.ShelterId != request.ShelterId;
        target.Role = request.Role;
        target.ShelterId = request.ShelterId;
        await db.SaveChangesAsync(ct);
        if (changed)
        {
            // Existing tokens carry the previous role claim; the user signs in again to receive the new one.
            await auth.RevokeAllAsync(target.Id, RevocationReasons.RoleChange, ct);
        }
        await transaction.CommitAsync(ct);
        return Resources.User(target);
    }
}
