using System.Globalization;
using Iyzipay.Model;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

public static class IyzicoRetrieveSignatureValidator
{
    private static bool ValidField(
        string? value,
        int maxLength)
    {
        return !string.IsNullOrWhiteSpace(value) &&
               value.Length <= maxLength &&
               !value.Contains(':') &&
               !value.Any(char.IsControl) &&
               !value.Any(char.IsWhiteSpace);
    }

    private static string? NormalizeAmount(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) ||
            value.Length > 32 ||
            value.Any(c =>
                (c < '0' || c > '9') && c != '.'))
        {
            return null;
        }

        if (!decimal.TryParse(
                value,
                NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out var amount) ||
            amount <= 0)
        {
            return null;
        }

        return amount.ToString(
            "0.############################",
            CultureInfo.InvariantCulture);
    }

    internal static bool Verify(
        CheckoutForm? response,
        string? secretKey)
    {
        if (response is null ||
            response.Status != "success" ||
            response.PaymentStatus != "SUCCESS" ||
            !ValidField(response.PaymentId, 128) ||
            response.Currency != "TRY" ||
            !ValidField(response.BasketId, 64) ||
            !ValidField(response.ConversationId, 128) ||
            !ValidField(response.Token, 512))
        {
            return false;
        }

        var paidPrice = NormalizeAmount(response.PaidPrice);
        var price = NormalizeAmount(response.Price);

        if (paidPrice is null || price is null)
        {
            return false;
        }

        var signedContent = string.Join(
            ":",
            response.PaymentStatus,
            response.PaymentId,
            response.Currency,
            response.BasketId,
            response.ConversationId,
            paidPrice,
            price,
            response.Token);

        return IyzicoSignatureValidator.Verify(
            secretKey,
            response.Signature,
            signedContent);
    }
}
