namespace REAL_ESTATE_CLEAN.Infrastructure.Legal;

public sealed class BusinessOptions
{
    public string BrandName { get; set; } = "Estarelq";
    public string LegalName { get; set; } = "";
    public string TaxOffice { get; set; } = "";
    public string TaxNumber { get; set; } = "";
    public string MersisNumber { get; set; } = "";
    public string Address { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Website { get; set; } =
        "https://realestatefull.onrender.com";

    public bool HasBasicBusinessInformation =>
        !string.IsNullOrWhiteSpace(LegalName) &&
        !string.IsNullOrWhiteSpace(TaxOffice) &&
        !string.IsNullOrWhiteSpace(TaxNumber) &&
        !string.IsNullOrWhiteSpace(Address) &&
        !string.IsNullOrWhiteSpace(Email) &&
        !string.IsNullOrWhiteSpace(Phone);
}
