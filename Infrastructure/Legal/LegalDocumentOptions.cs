namespace REAL_ESTATE_CLEAN.Infrastructure.Legal;

public sealed class LegalDocumentOptions
{
    public string TermsVersion { get; set; } = "draft-1";
    public string PrivacyVersion { get; set; } = "draft-1";
    public string KvkkVersion { get; set; } = "draft-1";
    public string DistanceSalesVersion { get; set; } = "draft-1";
    public string PreInformationVersion { get; set; } = "draft-1";
    public string RefundVersion { get; set; } = "draft-1";
    public string DeliveryVersion { get; set; } = "draft-1";

    public bool DocumentsApproved { get; set; } = false;
}
