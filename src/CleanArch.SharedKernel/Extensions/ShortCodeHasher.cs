using System.Security.Cryptography;
using System.Text;

namespace CleanArch.SharedKernel.Extensions;

/// <summary>
/// Utility for hashing/verification of short codes (MFA).
/// Uses SHA256 with per-request salt; store {salt}:{hash} format.
/// </summary>
public static class ShortCodeHasher
{
    public static string Hash(string code)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        using var sha = SHA256.Create();
        var combined = salt.Concat(Encoding.UTF8.GetBytes(code)).ToArray();
        var hash = sha.ComputeHash(combined);
        return Convert.ToBase64String(salt) + ":" + Convert.ToBase64String(hash);
    }

    public static bool Verify(string code, string stored)
    {
        var parts = stored.Split(':');
        if (parts.Length != 2) return false;
        var salt = Convert.FromBase64String(parts[0]);
        var expected = Convert.FromBase64String(parts[1]);
        using var sha = SHA256.Create();
        var combined = salt.Concat(Encoding.UTF8.GetBytes(code)).ToArray();
        var computed = sha.ComputeHash(combined);
        // constant-time compare
        return CryptographicOperations.FixedTimeEquals(expected, computed);
    }
}