using System.Globalization;
using Iyzipay.Model.V2.Transaction;
using Iyzipay.Request.V2;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

internal static class IyzicoDailyReportScanner
{
    internal const int MaxTransactions = 50000;

    internal static TransactionReportItem? FindUnique(
        Func<RetrieveTransactionReportRequest,
            TransactionReport> retrieve,
        DateOnly transactionDate,
        DateOnly latestAllowedDate,
        string? expectedPaymentId,
        string? expectedTransactionId,
        string? expectedConversationId,
        string? expectedBasketId,
        long expectedAmountMinor,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (retrieve is null ||
            transactionDate == default ||
            latestAllowedDate == default ||
            transactionDate > latestAllowedDate ||
            !IyzicoPaymentIdValidator.IsValid(
                expectedPaymentId) ||
            !IyzicoPaymentIdValidator.IsValid(
                expectedTransactionId) ||
            string.IsNullOrWhiteSpace(
                expectedConversationId) ||
            expectedConversationId.Length > 128 ||
            string.IsNullOrWhiteSpace(
                expectedBasketId) ||
            expectedBasketId.Length > 64 ||
            expectedAmountMinor <= 0)
        {
            return null;
        }

        var paymentId = long.Parse(
            expectedPaymentId!,
            CultureInfo.InvariantCulture);

        var transactionId = long.Parse(
            expectedTransactionId!,
            CultureInfo.InvariantCulture);

        var seenTransactionIds = new HashSet<long>();

        TransactionReportItem? matchedItem = null;

        int? expectedTotalPages = null;
        int totalTransactions = 0;

        for (int page = 1;
             page <= IyzicoDailyReportRequestFactory.MaxPage;
             page++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var request =
                IyzicoDailyReportRequestFactory.Create(
                    transactionDate,
                    page,
                    latestAllowedDate);

            var response = retrieve(request);

            cancellationToken.ThrowIfCancellationRequested();

            if (!IyzicoDailyReportPageValidator.Verify(
                    request, response))
            {
                return null;
            }

            if (expectedTotalPages is null)
            {
                expectedTotalPages = response.TotalPageCount;
            }
            else if (
                expectedTotalPages != response.TotalPageCount)
            {
                return null;
            }

            if (response.Transactions.Count >
                MaxTransactions - totalTransactions)
            {
                return null;
            }

            totalTransactions += response.Transactions.Count;

            if (response.Transactions.Count == 0 &&
                expectedTotalPages > 1)
            {
                return null;
            }

            foreach (var item in response.Transactions)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (item.TransactionId <= 0 ||
                    !seenTransactionIds.Add(
                        item.TransactionId))
                {
                    return null;
                }

                bool related =
                    item.PaymentId == paymentId ||
                    item.PaymentTransactionId == transactionId ||
                    string.Equals(
                        item.ConversationId,
                        expectedConversationId,
                        StringComparison.Ordinal) ||
                    string.Equals(
                        item.BasketId,
                        expectedBasketId,
                        StringComparison.Ordinal);

                if (!related)
                    continue;

                if (!IyzicoDailyReportItemValidator.Verify(
                        item,
                        expectedPaymentId,
                        expectedTransactionId,
                        expectedConversationId,
                        expectedBasketId,
                        expectedAmountMinor))
                {
                    return null;
                }

                if (matchedItem is not null)
                    return null;

                matchedItem = item;
            }

            if (page == expectedTotalPages)
            {
                cancellationToken.ThrowIfCancellationRequested();

                return matchedItem;
            }
        }

        return null;
    }
}
