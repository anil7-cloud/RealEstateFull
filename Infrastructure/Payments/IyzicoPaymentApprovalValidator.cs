using Iyzipay.Model;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

public static class IyzicoPaymentApprovalValidator
{
    internal static bool Verify(
        CheckoutForm? response,
        PaymentOrder? order,
        PaymentCheckoutSession? session,
        string? secretKey)
    {
        if (response is null)
        {
            return false;
        }

        if (!IyzicoPaymentMatchValidator.Verify(
                response,
                order,
                session,
                secretKey))
        {
            return false;
        }

        if (response.FraudStatus != 1)
        {
            return false;
        }

        if (!string.Equals(
                response.Phase,
                "AUTH",
                StringComparison.Ordinal))
        {
            return false;
        }

        if (response.Installment != 1)
        {
            return false;
        }

        return true;
    }
}
