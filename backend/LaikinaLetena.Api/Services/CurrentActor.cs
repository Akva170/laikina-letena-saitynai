using System.Security.Claims;
using LaikinaLetena.Api.Data;
using LaikinaLetena.Api.Infrastructure;
using LaikinaLetena.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LaikinaLetena.Api.Services;

public sealed class CurrentActor(ShelterDbContext db, IHttpContextAccessor accessor)
{
    public async Task<Actor> RequireAsync(CancellationToken ct)
    {
        var principal = accessor.HttpContext?.User;
        if (principal?.Identity?.IsAuthenticated != true || !long.TryParse(principal.FindFirstValue("sub"), out var id))
        {
            throw ApiException.Unauthorized();
        }
        return await db.Actors.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw ApiException.Unauthorized();
    }

    public Guid RequireSessionId() =>
        Guid.TryParse(accessor.HttpContext?.User.FindFirstValue(TokenService.SessionClaim), out var id) ? id : throw ApiException.Unauthorized();

    public static void ManageShelter(Actor actor, long shelterId)
    {
        if (actor.Role != Roles.Administrator && !(actor.Role == Roles.Staff && actor.ShelterId == shelterId))
        {
            throw ApiException.Forbidden();
        }
    }

    public static void Administrator(Actor actor)
    {
        if (actor.Role != Roles.Administrator) { throw ApiException.Forbidden(); }
    }
}
