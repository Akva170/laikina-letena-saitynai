using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace LaikinaLetena.Api.Services;

// RFC 6238 TOTP (HMAC-SHA1, 30 s, 6 digits): the parameters every authenticator app supports by default.
public static class Totp
{
    public const int Digits = 6;
    public const int PeriodSeconds = 30;
    public const string Algorithm = "SHA1";
    private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public static byte[] NewSecret() => RandomNumberGenerator.GetBytes(20);

    public static long Step(DateTimeOffset time) => time.ToUnixTimeSeconds() / PeriodSeconds;

    public static string Code(byte[] secret, long step)
    {
        Span<byte> counter = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(counter, step);
        Span<byte> hash = stackalloc byte[HMACSHA1.HashSizeInBytes];
        // SHA-1 is mandated here by RFC 6238 / authenticator apps; HMAC-SHA1 is not affected by SHA-1 collisions.
        HMACSHA1.HashData(secret, counter, hash);
        var offset = hash[^1] & 0x0F;
        var value = (BinaryPrimitives.ReadInt32BigEndian(hash.Slice(offset, 4)) & 0x7FFFFFFF) % 1_000_000;
        return value.ToString("D6", System.Globalization.CultureInfo.InvariantCulture);
    }

    // Accepts the current step and one step either side for clock drift; returns the matched step.
    public static long? Match(byte[] secret, string code, DateTimeOffset now)
    {
        var current = Step(now);
        long? matched = null;
        var input = Encoding.ASCII.GetBytes(code);
        for (var step = current - 1; step <= current + 1; step++)
        {
            // Every candidate is compared in constant time; no early exit reveals which step matched.
            if (CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Code(secret, step)), input)) { matched ??= step; }
        }
        return matched;
    }

    public static string ToBase32(ReadOnlySpan<byte> data)
    {
        var result = new StringBuilder((data.Length * 8 + 4) / 5);
        int buffer = 0, bits = 0;
        foreach (var value in data)
        {
            buffer = (buffer << 8) | value;
            bits += 8;
            while (bits >= 5)
            {
                result.Append(Base32Alphabet[(buffer >> (bits - 5)) & 31]);
                bits -= 5;
            }
        }
        if (bits > 0) { result.Append(Base32Alphabet[(buffer << (5 - bits)) & 31]); }
        return result.ToString();
    }

    public static string OtpauthUri(string issuer, string account, byte[] secret) =>
        $"otpauth://totp/{Uri.EscapeDataString(issuer)}:{Uri.EscapeDataString(account)}?secret={ToBase32(secret)}" +
        $"&issuer={Uri.EscapeDataString(issuer)}&algorithm={Algorithm}&digits={Digits}&period={PeriodSeconds}";
}
