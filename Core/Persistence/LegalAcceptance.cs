using System.ComponentModel.DataAnnotations;

namespace REAL_ESTATE_CLEAN.Core.Persistence;

public sealed class LegalAcceptance
{
    public long Id { get; set; }

    public int UserId { get; set; }

    public long PaymentOrderId { get; set; }

    [Required]
    [MaxLength(64)]
    public string DocumentType { get; set; } = "";

    [Required]
    [MaxLength(64)]
    public string DocumentVersion { get; set; } = "";

    [Required]
    [MaxLength(64)]
    public string DocumentHash { get; set; } = "";

    [Required]
    [MaxLength(200000)]
    public string DocumentContent { get; set; } = "";

    public DateTime AcceptedAtUtc { get; set; }
}
