using LaikinaLetena.Api.Contracts;
using LaikinaLetena.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaikinaLetena.Api.Controllers;

[ApiController, Route("api/auth")]
public sealed class AuthController(AuthService auth, TwoFactorService twoFactor, CurrentActor current) : ControllerBase
{
    [HttpPost("register")]
    [ProducesResponseType<UserResource>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Register(RegisterRequest input, CancellationToken ct)
    {
        var resource = Resources.Me(await auth.RegisterAsync(input, ct));
        return Created(resource.Links["self"], resource);
    }

    [HttpPost("login")]
    public async Task<TokenResponse> Login(LoginRequest input, CancellationToken ct)
    {
        var result = await auth.LoginAsync(input, ct);
        Response.Headers.CacheControl = "no-store";
        return result;
    }

    [HttpPost("refresh")]
    public async Task<TokenResponse> Refresh(RefreshRequest input, CancellationToken ct)
    {
        var result = await auth.RefreshAsync(input, ct);
        Response.Headers.CacheControl = "no-store";
        return result;
    }

    [Authorize, HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await auth.LogoutAsync(current.RequireSessionId(), ct);
        return NoContent();
    }

    [Authorize, HttpGet("me")]
    public async Task<UserResource> Me(CancellationToken ct) => Resources.Me(await current.RequireAsync(ct));

    [Authorize, HttpPost("two-factor/setup")]
    public async Task<TwoFactorSetupResponse> SetupTwoFactor(CancellationToken ct)
    {
        var result = await twoFactor.SetupAsync((await current.RequireAsync(ct)).Id, ct);
        Response.Headers.CacheControl = "no-store";
        return result;
    }

    [Authorize, HttpPost("two-factor/enable")]
    public async Task<RecoveryCodesResponse> EnableTwoFactor(TwoFactorCodeRequest input, CancellationToken ct)
    {
        var actor = await current.RequireAsync(ct);
        var result = await twoFactor.EnableAsync(actor.Id, current.RequireSessionId(), input, ct);
        Response.Headers.CacheControl = "no-store";
        return result;
    }

    [Authorize, HttpPost("two-factor/disable")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DisableTwoFactor(TwoFactorDisableRequest input, CancellationToken ct)
    {
        await twoFactor.DisableAsync((await current.RequireAsync(ct)).Id, input, AuthService.PasswordMatches, ct);
        return NoContent();
    }
}
