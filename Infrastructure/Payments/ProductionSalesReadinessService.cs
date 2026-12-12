using Microsoft.Extensions.Configuration;
using REAL_ESTATE_CLEAN.Infrastructure.Legal;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

public sealed class ProductionSalesReadinessService
{
    private readonly IConfiguration _configuration;

    public ProductionSalesReadinessService(
        IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public IReadOnlyList<string> GetMissingRequirements()
    {
        var missing = new List<string>();

        var legal = new LegalReadinessService(_configuration);

        missing.AddRange(legal.GetMissingRequirements());

        var catalog = new LegalDocumentCatalog(
            _configuration, legal);

        var documents = new[]
        {
            "Terms",
            "Privacy",
            "Kvkk",
            "DistanceSales",
            "PreInformation",
            "Refund",
            "Delivery"
        };

        foreach (var type in documents)
        {
            if (catalog.GetDocument(type) is null)
                missing.Add($"Approved document unavailable: {type}");
        }

        if (!_configuration.GetValue<bool>("Iyzico:Enabled"))
            missing.Add("Payment system disabled.");

        if (_configuration["Iyzico:Mode"] != "Production")
            missing.Add("Production payment mode unavailable.");

        if (_configuration["Iyzico:BaseUrl"] !=
            "https://api.iyzipay.com")
            missing.Add("Production endpoint unavailable.");

        if (string.IsNullOrWhiteSpace(
                _configuration["Iyzico:ApiKey"]) ||
            string.IsNullOrWhiteSpace(
                _configuration["Iyzico:SecretKey"]))
            missing.Add("Payment credentials unavailable.");

        try
        {
            var callback = new IyzicoCallbackOptions(
                _configuration).GetCallbackUrl();

            if (callback !=
                "https://realestatefull.onrender.com/api/payments/iyzico/callback")
                missing.Add("Production callback mismatch.");
        }
        catch (InvalidOperationException)
        {
            missing.Add("Production callback invalid.");
        }

        var email = _configuration
            .GetSection("LegalEmail")
            .Get<LegalEmailOptions>();

        if (email?.IsReady != true)
            missing.Add("Contract email configuration incomplete.");

        missing.Add("Production payment verification remains locked.");
        missing.Add("Trusted proxy configuration not verified.");

        return missing;
    }

    public bool IsReady()
        => GetMissingRequirements().Count == 0;
}
