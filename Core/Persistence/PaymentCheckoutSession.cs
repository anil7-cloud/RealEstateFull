using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace REAL_ESTATE_CLEAN.Core.Persistence;

[Index(nameof(ConversationId), IsUnique = true)]
[Index(nameof(UserId),
    Name = "IX_PaymentCheckoutSessions_ActiveUser",
    IsUnique = true)]
[Index(nameof(PaymentOrderId), IsUnique = true)]
[Index(nameof(Provider), nameof(Token), IsUnique = true)]
[Index(nameof(UserId), nameof(CreatedAt))]
public sealed class PaymentCheckoutSession
{
    public long Id { get; set; }

    public long PaymentOrderId { get; set; }

    public int UserId { get; set; }

    [MaxLength(16)]
    public string PaymentEnvironment { get; set; } = "Unknown";



    [MaxLength(32)]
    public string Provider { get; set; } = "Iyzico";

    [MaxLength(128)]
    public string ConversationId { get; set; } =
        Guid.NewGuid().ToString("N");

    [MaxLength(512)]
    public string? Token { get; set; }

    [MaxLength(32)]
    public string Status { get; set; } = "Initializing";

    public DateTime CreatedAt { get; set; } =
        DateTime.UtcNow;

    public DateTime ExpiresAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    public DateTime? LastVerifiedAt { get; set; }
}
