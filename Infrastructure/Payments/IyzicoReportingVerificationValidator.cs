using Iyzipay.Model;
using Iyzipay.Model.V2.Transaction;
using Iyzipay.Request.V2;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

internal static class IyzicoReportingVerificationValidator
{
    internal static bool Verify(
        RetrieveTransactionDetailRequest? request,
        TransactionDetail? report,
        CheckoutForm? checkout,
        PaymentOrder? order,
        PaymentCheckoutSession? session,
        string? secretKey,
        bool sandboxCompatibility = false)
    {
        if (request is null ||
            report is null ||
            checkout is null ||
            order is null ||
            session is null)
        {
            return false;
        }

        if (!IyzicoReportingCorrelationValidator.Verify(
                request, report))
        {
            return false;
        }

        if (!string.Equals(
                request.PaymentId,
                checkout.PaymentId,
                StringComparison.Ordinal) ||
            !string.Equals(
                request.PaymentConversationId,
                session.ConversationId,
                StringComparison.Ordinal))
        {
            return false;
        }

        return IyzicoTransactionDetailValidator
            .VerifyConsistency(
                report,
                checkout,
                order,
                session,
                secretKey,
                sandboxCompatibility);
    }
}
