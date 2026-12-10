using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace REAL_ESTATE_CLEAN.Core.Persistence;

[Index(nameof(OrderNumber), IsUnique = true)]
[Index(nameof(Provider), nameof(ProviderTransactionId), IsUnique = true)]
[Index(nameof(UserId), nameof(CreatedAt))]
public sealed class PaymentOrder
{
    public long Id { get; set; }

    [MaxLength(64)]
    public string OrderNumber { get; set; } =
        Guid.NewGuid().ToString("N");

    public int UserId { get; set; }

    [MaxLength(16)]
    public string PaymentEnvironment { get; set; } = "Unknown";

    [MaxLength(254)]
    public string? ContractRecipientEmail { get; set; }

    public DateTime? ContractRecipientVerifiedAtUtc { get; set; }



    [MaxLength(32)]
    public string OrderType { get; set; } = "Subscription";

    [MaxLength(32)]
    public string PlanCode { get; set; } = string.Empty;

    public long AmountMinor { get; set; }

    [MaxLength(3)]
    public string Currency { get; set; } = "TRY";

    [MaxLength(32)]
    public string Status { get; set; } = "Pending";

    [MaxLength(32)]
    public string? Provider { get; set; }

    [MaxLength(128)]
    public string? ProviderTransactionId { get; set; }

    public int? SubscriptionId { get; set; }

    public int Quantity { get; set; } = 1;

    public DateTime CreatedAt { get; set; } =
        DateTime.UtcNow;

    public DateTime ExpiresAt { get; set; }

    public DateTime? PaidAt { get; set; }

    public DateTime? FulfilledAt { get; set; }
}
