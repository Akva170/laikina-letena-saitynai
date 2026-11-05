using LaikinaLetena.Api.Contracts;
using LaikinaLetena.Api.Data;
using LaikinaLetena.Api.Infrastructure;
using LaikinaLetena.Api.Models;
using LaikinaLetena.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LaikinaLetena.Api.Controllers;

[ApiController, Route("api/auth")]
public sealed class AuthController(ShelterDbContext db, TokenService tokens) : ControllerBase
{
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest input, CancellationToken ct)
    {
        RequestBodies.Validate(input);
        var email = input.Email.Trim().ToLowerInvariant();
        var actor = await db.Actors.AsNoTracking().SingleOrDefaultAsync(x => x.Email == email, ct);
        if (actor is null || new PasswordHasher<Actor>().VerifyHashedPassword(actor, actor.PasswordHash, input.Password) == PasswordVerificationResult.Failed)
        {
            throw ApiException.Unauthorized();
        }
        return Ok(tokens.Issue(actor));
    }
}
