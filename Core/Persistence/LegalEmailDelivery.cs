using System.ComponentModel.DataAnnotations;

namespace REAL_ESTATE_CLEAN.Core.Persistence;

public sealed class LegalEmailDelivery
{
    [Key]
    public long PaymentOrderId { get; set; }

    [MaxLength(32)]
    public string Status { get; set; } = "Pending";

    public int Attempts { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime NextAttemptAtUtc { get; set; }

    public DateTime? SentAtUtc { get; set; }

    public DateTime? LeaseUntilUtc { get; set; }

    [MaxLength(64)]
    public string? LeaseToken { get; set; }
}
