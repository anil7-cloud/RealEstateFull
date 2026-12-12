using Iyzipay;
using Microsoft.Extensions.Configuration;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

public sealed class IyzicoOptionsFactory
{
    private readonly IConfiguration _configuration;
    private readonly Microsoft.Extensions.Hosting.IHostEnvironment _environment;

    private const string SandboxUrl =
        "https://sandbox-api.iyzipay.com";

    private const string ProductionUrl =
        "https://api.iyzipay.com";

    public IyzicoOptionsFactory(
        IConfiguration configuration,
        Microsoft.Extensions.Hosting.IHostEnvironment environment)
    {
        _configuration = configuration;
        _environment = environment;
    }

    public bool IsEnabled =>
        _configuration.GetValue<bool>("Iyzico:Enabled");

    public Options Create()
    {
        if (!IsEnabled)
            throw new InvalidOperationException(
                "Iyzico payments are disabled.");

        var mode =
            _configuration["Iyzico:Mode"] ?? "Sandbox";

        if (mode == "Sandbox" &&
            _environment.EnvironmentName != "Development")
            throw new InvalidOperationException(
                "Sandbox payments require Development environment.");

        var expectedUrl = mode switch
        {
            "Sandbox" => SandboxUrl,
            "Production" => ProductionUrl,
            _ => throw new InvalidOperationException(
                "Invalid Iyzico mode.")
        };

        var baseUrl =
            _configuration["Iyzico:BaseUrl"]
            ?? expectedUrl;

        if (!string.Equals(
                baseUrl,
                expectedUrl,
                StringComparison.Ordinal))
            throw new InvalidOperationException(
                "Invalid Iyzico endpoint.");

        if (mode == "Production")
        {
            var readiness =
                new ProductionSalesReadinessService(_configuration);

            if (!readiness.IsReady())
                throw new InvalidOperationException(
                    "Production sales requirements are incomplete.");

            throw new InvalidOperationException(
                "Production payment verification is locked.");
        }

        var apiKey =
            _configuration["Iyzico:ApiKey"];

        var secretKey =
            _configuration["Iyzico:SecretKey"];

        if (string.IsNullOrWhiteSpace(apiKey) ||
            string.IsNullOrWhiteSpace(secretKey))
            throw new InvalidOperationException(
                "Iyzico credentials are missing.");

        return new Options
        {
            ApiKey = apiKey,
            SecretKey = secretKey,
            BaseUrl = expectedUrl
        };
    }
}
