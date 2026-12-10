using Microsoft.Extensions.Configuration;

namespace REAL_ESTATE_CLEAN.Infrastructure.Legal;

public sealed record PublishedLegalDocument(
    string Type,
    string Version,
    string Content,
    string Hash);

public sealed class LegalDocumentCatalog
{
    private readonly IConfiguration _configuration;
    private readonly LegalReadinessService _readiness;

    public LegalDocumentCatalog(
        IConfiguration configuration,
        LegalReadinessService readiness)
    {
        _configuration = configuration;
        _readiness = readiness;
    }

    public PublishedLegalDocument? GetDocument(string type)
    {
        if (!_readiness.IsReady())
            return null;

        var versions = _readiness.GetDocuments();

        var version = type switch
        {
            "Terms" => versions.TermsVersion,
            "Privacy" => versions.PrivacyVersion,
            "Kvkk" => versions.KvkkVersion,
            "DistanceSales" => versions.DistanceSalesVersion,
            "PreInformation" => versions.PreInformationVersion,
            "Refund" => versions.RefundVersion,
            "Delivery" => versions.DeliveryVersion,
            _ => null
        };

        if (!LegalDocumentIntegrity.IsFinalVersion(version))
            return null;

        var content =
            _configuration[$"LegalContent:{type}:Content"];

        var approvedHash =
            _configuration[$"LegalContent:{type}:ApprovedHash"];

        var approvedVersion =
            _configuration[$"LegalContent:{type}:Version"];

        if (!string.Equals(
                version,
                approvedVersion,
                StringComparison.Ordinal))
            return null;

        if (!LegalDocumentIntegrity.Verify(
                content, approvedHash))
            return null;

        return new PublishedLegalDocument(
            type,
            version!,
            content!,
            LegalDocumentIntegrity.ComputeHash(content!));
    }
}
