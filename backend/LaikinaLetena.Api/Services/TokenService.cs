using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using LaikinaLetena.Api.Models;
using Microsoft.IdentityModel.Tokens;

namespace LaikinaLetena.Api.Services;

public sealed class TokenService
{
    public const string Issuer = "laikina-letena.local";
    public const string Audience = "laikina-letena.local-client";
    public SymmetricSecurityKey Key { get; } = new(RandomNumberGenerator.GetBytes(64));

    public object Issue(Actor actor)
    {
        var now = DateTime.UtcNow;
        var expiry = now.AddMinutes(15);
        var token = new JwtSecurityToken(Issuer, Audience,
            [new("sub", actor.Id.ToString(CultureInfo.InvariantCulture)), new("role", actor.Role), new("jti", Guid.NewGuid().ToString("N"))],
            now, expiry, new SigningCredentials(Key, SecurityAlgorithms.HmacSha256));
        return new { accessToken = new JwtSecurityTokenHandler().WriteToken(token), tokenType = "Bearer", expiresAt = expiry };
    }
}
