using System.Runtime.CompilerServices;
using System.Security.Cryptography;

namespace LaikinaLetena.Api.Tests;

// Every test run uses its own random signing key; it overrides User Secrets and is never written to disk.
internal static class TestSigningKey
{
    public static byte[] Value { get; } = RandomNumberGenerator.GetBytes(64);

    [ModuleInitializer]
    internal static void Initialize() =>
        Environment.SetEnvironmentVariable("Jwt__SigningKey", Convert.ToBase64String(Value));
}
