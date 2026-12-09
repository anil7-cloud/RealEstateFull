using System.Globalization;
using Iyzipay.Model;
using Iyzipay.Model.V2.Transaction;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

internal static class IyzicoTransactionDetailValidator
{
    internal static bool VerifyConsistency(
        TransactionDetail? report,
        CheckoutForm? checkout,
        PaymentOrder? order,
        PaymentCheckoutSession? session,
        string? secretKey,
        bool sandboxCompatibility = false)
    {
        if (report is null ||
            checkout is null ||
            order is null ||
            session is null)
        {
            return false;
        }

        if (!IyzicoPaymentApprovalValidator.Verify(
                checkout,
                order,
                session,
                secretKey))
        {
            return false;
        }

        if (report.Status != "success" ||
            report.Payments is null ||
            report.Payments.Count != 1)
        {
            return false;
        }

        var payment = report.Payments[0];

        if (payment is null ||
            payment.PaymentId <= 0)
        {
            return false;
        }

        if (!string.Equals(
                payment.PaymentId.ToString(
                    CultureInfo.InvariantCulture),
                checkout.PaymentId,
                StringComparison.Ordinal))
        {
            return false;
        }

        if (!string.Equals(
                payment.PaymentConversationId,
                session.ConversationId,
                StringComparison.Ordinal) ||
            (!string.Equals(
                payment.BasketId,
                order.OrderNumber,
                StringComparison.Ordinal) &&
             !(sandboxCompatibility &&
               !string.IsNullOrWhiteSpace(payment.BasketId) &&
               payment.BasketId.Length <= 19 &&
               payment.BasketId.All(c => c >= '0' && c <= '9') &&
               long.TryParse(payment.BasketId, out var sandboxBasketId) &&
               sandboxBasketId > 0)))
        {
            return false;
        }

        if (payment.PaymentStatus != 1)
        {
            return false;
        }

        if (payment.Currency != order.Currency ||
            payment.FraudStatus != 1 ||
            payment.Installment != 1 ||
            payment.Phase != "AUTH")
        {
            return false;
        }

        if (!IyzicoPaymentMatchValidator.MatchesAmount(
                payment.Price,
                order.AmountMinor) ||
            !IyzicoPaymentMatchValidator.MatchesAmount(
                payment.PaidPrice,
                order.AmountMinor))
        {
            return false;
        }

        if (sandboxCompatibility &&
            payment.PaymentRefundStatus != "NOT_REFUNDED")
        {
            return false;
        }

        if (string.Equals(
                payment.PaymentRefundStatus,
                "PARTIALLY_REFUNDED",
                StringComparison.OrdinalIgnoreCase) ||
            string.Equals(
                payment.PaymentRefundStatus,
                "TOTALLY_REFUNDED",
                StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (payment.Cancels is null ||
            payment.Cancels.Count != 0)
        {
            return false;
        }

        if (payment.ItemTransactions is null ||
            payment.ItemTransactions.Count != 1)
        {
            return false;
        }

        var item = payment.ItemTransactions[0];

        if (item is null ||
            (!string.Equals(
                item.ItemId,
                order.OrderNumber,
                StringComparison.Ordinal) &&
             !(sandboxCompatibility &&
               string.IsNullOrEmpty(item.ItemId))) ||
            string.IsNullOrWhiteSpace(
                item.PaymentTransactionId))
        {
            return false;
        }

        if (item.TransactionStatus != 2)
        {
            return false;
        }

        if (!IyzicoPaymentMatchValidator.MatchesAmount(
                item.Price,
                order.AmountMinor) ||
            !IyzicoPaymentMatchValidator.MatchesAmount(
                item.PaidPrice,
                order.AmountMinor))
        {
            return false;
        }

        if (item.Refunds is null ||
            item.Refunds.Count != 0)
        {
            return false;
        }


        if (checkout.PaymentItems is null ||
            checkout.PaymentItems.Count != 1)
        {
            return false;
        }

        var checkoutItem = checkout.PaymentItems[0];

        if (checkoutItem is null ||
            !string.Equals(
                checkoutItem.ItemId,
                order.OrderNumber,
                StringComparison.Ordinal))
        {
            return false;
        }

        var transactionId = checkoutItem.PaymentTransactionId;

        if (string.IsNullOrWhiteSpace(transactionId) ||
            transactionId.Length > 128 ||
            transactionId.Any(c => c < '0' || c > '9') ||
            !long.TryParse(
                transactionId,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var numericTransactionId) ||
            numericTransactionId <= 0)
        {
            return false;
        }

        if (!string.Equals(
                transactionId,
                item.PaymentTransactionId,
                StringComparison.Ordinal))
        {
            return false;
        }

        if (!IyzicoPaymentMatchValidator.MatchesAmount(
                checkoutItem.Price,
                order.AmountMinor) ||
            !IyzicoPaymentMatchValidator.MatchesAmount(
                checkoutItem.PaidPrice,
                order.AmountMinor))
        {
            return false;
        }

        // Consistency only.
        // This result does not authorize fulfillment.
        // Reporting status and actual payment time
        // require separate verification.

        return true;
    }
}
