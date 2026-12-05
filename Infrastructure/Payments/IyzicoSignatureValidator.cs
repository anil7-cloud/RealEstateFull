using System.Security.Cryptography;
using System.Text;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

public static class IyzicoSignatureValidator
{
    internal static bool Verify(
        string? secretKey,
        string? signature,
        string? signedContent)
    {
        if (string.IsNullOrWhiteSpace(secretKey) ||
            string.IsNullOrWhiteSpace(signature) ||
            string.IsNullOrEmpty(signedContent) ||
            signature.Length != 64)
        {
            return false;
        }

        byte[] received;

        try
        {
            received = Convert.FromHexString(signature);
        }
        catch (FormatException)
        {
            return false;
        }

        var key = Encoding.UTF8.GetBytes(secretKey);

        try
        {
            var content =
                Encoding.UTF8.GetBytes(signedContent);

            var expected =
                HMACSHA256.HashData(key, content);

            return CryptographicOperations.FixedTimeEquals(
                expected,
                received);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }
}
