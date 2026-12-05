using Iyzipay;
using Microsoft.Extensions.Configuration;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

public sealed class IyzicoOptionsFactory
{
    private readonly IConfiguration _configuration;

    private const string SandboxUrl =
        "https://sandbox-api.iyzipay.com";

    public IyzicoOptionsFactory(
        IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public bool IsEnabled =>
        _configuration.GetValue<bool>("Iyzico:Enabled");

    public Options Create()
    {
        if (!IsEnabled)
        {
            throw new InvalidOperationException(
                "Iyzico payments are disabled.");
        }

        var apiKey =
            _configuration["Iyzico:ApiKey"];

        var secretKey =
            _configuration["Iyzico:SecretKey"];

        var baseUrl =
            _configuration["Iyzico:BaseUrl"]
            ?? SandboxUrl;

        if (!string.Equals(
                baseUrl,
                SandboxUrl,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Only Iyzico sandbox is allowed.");
        }

        if (string.IsNullOrWhiteSpace(apiKey) ||
            string.IsNullOrWhiteSpace(secretKey))
        {
            throw new InvalidOperationException(
                "Iyzico credentials are missing.");
        }

        return new Options
        {
            ApiKey = apiKey,
            SecretKey = secretKey,
            BaseUrl = SandboxUrl
        };
    }
}
