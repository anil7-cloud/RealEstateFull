using System.Globalization;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

internal static class IyzicoPaymentIdValidator
{
    internal static bool IsValid(string? paymentId)
    {
        if (string.IsNullOrWhiteSpace(paymentId) ||
            paymentId.Length > 19 ||
            paymentId.Any(c => c < '0' || c > '9'))
        {
            return false;
        }

        if (!long.TryParse(
                paymentId,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var numericPaymentId))
        {
            return false;
        }

        if (numericPaymentId <= 0)
        {
            return false;
        }

        return string.Equals(
            numericPaymentId.ToString(
                CultureInfo.InvariantCulture),
            paymentId,
            StringComparison.Ordinal);
    }
}
