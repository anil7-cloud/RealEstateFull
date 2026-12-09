using Microsoft.AspNetCore.WebUtilities;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

public static class IyzicoPaymentPageValidator
{
    private const string SandboxHost =
        "sandbox-cpp.iyzipay.com";

    private const string ProductionHost =
        "cpp.iyzipay.com";

    internal static bool Verify(
        string? paymentPageUrl,
        string? expectedToken,
        string mode = "Sandbox")
    {
        var expectedHost = mode switch
        {
            "Sandbox" => SandboxHost,
            "Production" => ProductionHost,
            _ => null
        };

        if (expectedHost is null)
            return false;

        if (string.IsNullOrWhiteSpace(paymentPageUrl) ||
            paymentPageUrl.Length > 4096 ||
            string.IsNullOrWhiteSpace(expectedToken) ||
            expectedToken.Length > 512 ||
            expectedToken.Any(char.IsControl) ||
            expectedToken.Any(char.IsWhiteSpace) ||
            paymentPageUrl.Any(char.IsControl) ||
            paymentPageUrl.Any(char.IsWhiteSpace) ||
            paymentPageUrl.Contains((char)92))
        {
            return false;
        }

        if (!Uri.TryCreate(
                paymentPageUrl,
                UriKind.Absolute,
                out var uri))
        {
            return false;
        }

        if (uri.Scheme != Uri.UriSchemeHttps ||
            !string.Equals(
                uri.Host,
                expectedHost,
                StringComparison.OrdinalIgnoreCase) ||
            !uri.IsDefaultPort ||
            !string.IsNullOrEmpty(uri.UserInfo) ||
            !string.IsNullOrEmpty(uri.Fragment) ||
            uri.AbsolutePath != "/")
        {
            return false;
        }

        var query = QueryHelpers.ParseQuery(uri.Query);

        if (!query.TryGetValue("token", out var tokens) ||
            tokens.Count != 1 ||
            !string.Equals(
                tokens[0],
                expectedToken,
                StringComparison.Ordinal))
        {
            return false;
        }

        foreach (var parameter in query)
        {
            if (parameter.Key != "token" &&
                parameter.Key != "lang")
            {
                return false;
            }
        }

        if (query.TryGetValue("lang", out var languages))
        {
            if (languages.Count != 1 ||
                (languages[0] != "tr" &&
                 languages[0] != "en"))
            {
                return false;
            }
        }

        return true;
    }
}
