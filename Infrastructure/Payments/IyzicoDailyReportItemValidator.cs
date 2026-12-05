using System.Globalization;
using Iyzipay.Model.V2.Transaction;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

internal static class IyzicoDailyReportItemValidator
{
    internal static bool Verify(
        TransactionReportItem? item,
        string? expectedPaymentId,
        string? expectedTransactionId,
        string? expectedConversationId,
        string? expectedBasketId,
        long expectedAmountMinor)
    {
        if (item is null)
            return false;

        if (!IyzicoPaymentIdValidator.IsValid(
                expectedPaymentId) ||
            !IyzicoPaymentIdValidator.IsValid(
                expectedTransactionId))
            return false;

        if (string.IsNullOrWhiteSpace(
                expectedConversationId) ||
            expectedConversationId.Length > 128 ||
            string.IsNullOrWhiteSpace(
                expectedBasketId) ||
            expectedBasketId.Length > 64 ||
            expectedAmountMinor <= 0)
            return false;

        if (item.PaymentId <= 0 ||
            item.PaymentTransactionId <= 0 ||
            item.TransactionId <= 0)
            return false;

        if (!string.Equals(
                item.PaymentId.ToString(
                    CultureInfo.InvariantCulture),
                expectedPaymentId,
                StringComparison.Ordinal))
            return false;

        if (!string.Equals(
                item.PaymentTransactionId.ToString(
                    CultureInfo.InvariantCulture),
                expectedTransactionId,
                StringComparison.Ordinal))
            return false;

        if (!string.Equals(
                item.ConversationId,
                expectedConversationId,
                StringComparison.Ordinal))
            return false;

        if (!string.Equals(
                item.BasketId,
                expectedBasketId,
                StringComparison.Ordinal))
            return false;

        if (item.TransactionType != "PAYMENT" ||
            item.PaymentPhase != "AUTH" ||
            item.TransactionStatus != 2 ||
            item.TransactionCurrency != "TRY" ||
            item.Installment != 1)
            return false;

        if (!IyzicoPaymentMatchValidator.MatchesAmount(
                item.Price,
                expectedAmountMinor) ||
            !IyzicoPaymentMatchValidator.MatchesAmount(
                item.PaidPrice,
                expectedAmountMinor))
            return false;

        if (string.IsNullOrWhiteSpace(
                item.TransactionDate) ||
            item.TransactionDate.Length > 64 ||
            item.TransactionDate.Any(char.IsControl))
            return false;

        // Consistency only.
        // Does not authorize payment fulfillment.
        return true;
    }
}
