using System.ComponentModel.DataAnnotations;

namespace REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

public static class PaymentBillingValidator
{
    public static void Validate(PaymentBillingDetails? details)
    {
        if (details is null)
        {
            throw new ArgumentException(
                "Fatura bilgileri zorunludur.");
        }

        var context = new ValidationContext(details);

        var results = new List<ValidationResult>();

        if (!Validator.TryValidateObject(
                details,
                context,
                results,
                validateAllProperties: true))
        {
            throw new ArgumentException(
                "Fatura bilgileri eksik veya gecersiz.");
        }

        if (string.IsNullOrWhiteSpace(details.IdentityNumber) ||
            string.IsNullOrWhiteSpace(details.BillingAddress) ||
            string.IsNullOrWhiteSpace(details.RegistrationAddress) ||
            string.IsNullOrWhiteSpace(details.City) ||
            string.IsNullOrWhiteSpace(details.Country))
        {
            throw new ArgumentException(
                "Zorunlu fatura alanlari bos olamaz.");
        }

        if (details.IdentityNumber.Any(char.IsControl) ||
            details.BillingAddress.Any(char.IsControl) ||
            details.RegistrationAddress.Any(char.IsControl) ||
            details.City.Any(char.IsControl) ||
            details.Country.Any(char.IsControl) ||
            (details.ZipCode?.Any(char.IsControl) ?? false))
        {
            throw new ArgumentException(
                "Fatura bilgileri gecersiz karakter iceriyor.");
        }
    }
}
