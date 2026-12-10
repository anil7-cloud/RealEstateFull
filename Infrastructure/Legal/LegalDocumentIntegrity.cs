using System.Security.Cryptography;
using System.Text;

namespace REAL_ESTATE_CLEAN.Infrastructure.Legal;

public static class LegalDocumentIntegrity
{
    public static string ComputeHash(string content)
    {
        ArgumentNullException.ThrowIfNull(content);

        if (string.IsNullOrWhiteSpace(content) ||
            content.Length > 200000)
        {
            throw new ArgumentException(
                "Invalid document content.",
                nameof(content));
        }

        return Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes(content)));
    }

    public static bool IsFinalVersion(string? version)
    {
        return !string.IsNullOrWhiteSpace(version) &&
            version.Length <= 64 &&
            version == version.Trim() &&
            !version.Any(char.IsControl) &&
            !version.StartsWith(
                "draft",
                StringComparison.OrdinalIgnoreCase);
    }

    public static bool Verify(
        string? content,
        string? expectedHash)
    {
        if (string.IsNullOrWhiteSpace(content) ||
            content.Length > 200000 ||
            string.IsNullOrWhiteSpace(expectedHash) ||
            expectedHash.Length != 64 ||
            !expectedHash.All(Uri.IsHexDigit))
        {
            return false;
        }

        var actual = SHA256.HashData(
            Encoding.UTF8.GetBytes(content));

        var expected = Convert.FromHexString(expectedHash);

        return CryptographicOperations.FixedTimeEquals(
            actual, expected);
    }
}
