using System.Security.Cryptography;
using System.Text;

namespace REAL_ESTATE_CLEAN.Infrastructure.Auth;

public static class EmailVerificationToken
{
    public static TimeSpan Lifetime =>
        TimeSpan.FromMinutes(15);

    public static string Create()
    {
        return Convert.ToHexString(
            RandomNumberGenerator.GetBytes(32));
    }

    public static string Hash(string token)
    {
        return Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes(token)));
    }

    public static bool Verify(
        string? token,
        string? expectedHash,
        DateTime? expiresAtUtc,
        DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(token) ||
            token.Length != 64 ||
            !token.All(Uri.IsHexDigit) ||
            string.IsNullOrWhiteSpace(expectedHash) ||
            expectedHash.Length != 64 ||
            !expectedHash.All(Uri.IsHexDigit) ||
            !expiresAtUtc.HasValue ||
            expiresAtUtc.Value <= nowUtc)
            return false;

        return CryptographicOperations.FixedTimeEquals(
            Convert.FromHexString(Hash(token)),
            Convert.FromHexString(expectedHash));
    }
}
