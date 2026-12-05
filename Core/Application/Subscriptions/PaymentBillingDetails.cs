using System.ComponentModel.DataAnnotations;

namespace REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

public sealed class PaymentBillingDetails
{
    [Required]
    [StringLength(32)]
    public string IdentityNumber { get; set; } = "";

    [Required]
    [StringLength(500)]
    public string BillingAddress { get; set; } = "";

    [Required]
    [StringLength(500)]
    public string RegistrationAddress { get; set; } = "";

    [Required]
    [StringLength(100)]
    public string City { get; set; } = "";

    [Required]
    [StringLength(100)]
    public string Country { get; set; } = "Turkey";

    [StringLength(20)]
    public string? ZipCode { get; set; }
}
