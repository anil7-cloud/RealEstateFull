using Iyzipay.Model;
using Iyzipay.Request.V2;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

internal static class IyzicoReportingRequestFactory
{
    internal static RetrieveTransactionDetailRequest CreateDetail(
        CheckoutForm? checkout,
        PaymentOrder? order,
        PaymentCheckoutSession? session,
        string? secretKey)
    {
        if (checkout is null ||
            order is null ||
            session is null)
        {
            throw new InvalidOperationException(
                "Missing payment verification data.");
        }

        if (!IyzicoPaymentApprovalValidator.Verify(
                checkout,
                order,
                session,
                secretKey))
        {
            throw new InvalidOperationException(
                "Payment approval verification failed.");
        }

        var paymentId = checkout.PaymentId;

        if (!IyzicoPaymentIdValidator.IsValid(paymentId))
        {
            throw new InvalidOperationException(
                "Invalid payment identifier.");
        }

        return new RetrieveTransactionDetailRequest
        {
            Locale = "tr",
            ConversationId = Guid.NewGuid().ToString("N"),
            PaymentConversationId = session.ConversationId,
            PaymentId = paymentId
        };
    }
}
