using System.Buffers.Text;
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
    public const string SessionClaim = "sid";
    public static readonly TimeSpan AccessLifetime = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan RefreshLifetime = TimeSpan.FromDays(7);
    private const int RefreshTokenBytes = 32;

    public SymmetricSecurityKey Key { get; }

    public TokenService(IConfiguration configuration)
    {
        // The HS256 secret comes from configuration (User Secrets locally, an environment variable when hosted).
        byte[] key;
        try { key = Convert.FromBase64String(configuration["Jwt:SigningKey"] ?? ""); }
        catch (FormatException) { key = []; }
        if (key.Length < 32)
        {
            throw new InvalidOperationException("Jwt:SigningKey nesukonfigūruotas: reikalinga base64 reikšmė, ne trumpesnė nei 256 bitai.");
        }
        Key = new SymmetricSecurityKey(key);
    }

    public (string Token, DateTimeOffset ExpiresAt) IssueAccess(Actor actor, Guid sessionId, DateTimeOffset now)
    {
        var expiresAt = now.Add(AccessLifetime);
        var token = new JwtSecurityToken(Issuer, Audience,
        [
            new("sub", actor.Id.ToString(CultureInfo.InvariantCulture)),
            new("role", actor.Role),
            new(SessionClaim, sessionId.ToString("D")),
            new("jti", Guid.NewGuid().ToString("N")),
            new("iat", now.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture), ClaimValueTypes.Integer64)
        ], now.UtcDateTime, expiresAt.UtcDateTime, new SigningCredentials(Key, SecurityAlgorithms.HmacSha256));
        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }

    // Opaque 256-bit random value; only its SHA-256 hash is stored, so the table alone does not reveal usable tokens.
    public static string NewRefreshToken() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(RefreshTokenBytes));

    public static byte[]? HashRefreshToken(string value)
    {
        // 32 bytes encode to exactly 43 unpadded base64url characters.
        if (value.Length != 43 || !Base64Url.IsValid(value)) { return null; }
        var raw = Base64Url.DecodeFromChars(value);
        return raw.Length == RefreshTokenBytes ? SHA256.HashData(raw) : null;
    }
}
