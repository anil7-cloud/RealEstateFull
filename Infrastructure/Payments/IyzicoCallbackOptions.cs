using Microsoft.Extensions.Configuration;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

public sealed class IyzicoCallbackOptions
{
    private readonly IConfiguration _configuration;

    public IyzicoCallbackOptions(
        IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public string GetCallbackUrl()
    {
        var value = _configuration["Iyzico:CallbackUrl"];

        if (string.IsNullOrWhiteSpace(value) ||
            !Uri.TryCreate(
                value,
                UriKind.Absolute,
                out var uri))
        {
            throw new InvalidOperationException(
                "Iyzico callback URL is missing or invalid.");
        }

        if (uri.Scheme != Uri.UriSchemeHttps ||
            uri.IsLoopback ||
            uri.HostNameType != UriHostNameType.Dns ||
            !uri.Host.Contains('.') ||
            !uri.IsDefaultPort ||
            !string.IsNullOrEmpty(uri.UserInfo) ||
            !string.IsNullOrEmpty(uri.Fragment) ||
            !string.IsNullOrEmpty(uri.Query) ||
            uri.AbsolutePath !=
                "/api/payments/iyzico/callback")
        {
            throw new InvalidOperationException(
                "Iyzico callback URL is not allowed.");
        }

        return uri.AbsoluteUri;
    }
}
