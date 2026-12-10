using Microsoft.Extensions.Configuration;

namespace REAL_ESTATE_CLEAN.Infrastructure.Legal;

public sealed class LegalReadinessService
{
    private readonly IConfiguration _configuration;

    public LegalReadinessService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public BusinessOptions GetBusiness()
    {
        return _configuration
            .GetSection("Business")
            .Get<BusinessOptions>() ?? new BusinessOptions();
    }

    public LegalDocumentOptions GetDocuments()
    {
        return _configuration
            .GetSection("LegalDocuments")
            .Get<LegalDocumentOptions>() ?? new LegalDocumentOptions();
    }

    public IReadOnlyList<string> GetMissingRequirements()
    {
        var business = GetBusiness();
        var documents = GetDocuments();
        var missing = new List<string>();

        if (!business.HasBasicBusinessInformation)
            missing.Add("Isletme bilgileri eksik.");

        if (!documents.DocumentsApproved)
            missing.Add("Hukuki belgeler onaylanmamis.");

        var versions = new[]
        {
            documents.TermsVersion,
            documents.PrivacyVersion,
            documents.KvkkVersion,
            documents.DistanceSalesVersion,
            documents.PreInformationVersion,
            documents.RefundVersion,
            documents.DeliveryVersion
        };

        if (versions.Any(v =>
            string.IsNullOrWhiteSpace(v) ||
            v.StartsWith("draft", StringComparison.OrdinalIgnoreCase)))
        {
            missing.Add("Nihai belge surumleri eksik.");
        }

        return missing;
    }

    public bool IsReady()
        => GetMissingRequirements().Count == 0;
}
