using System.Globalization;
using Iyzipay.Request.V2;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

internal static class IyzicoDailyReportRequestFactory
{
    internal const int MaxPage = 100;

    internal static RetrieveTransactionReportRequest Create(
        DateOnly transactionDate,
        int page,
        DateOnly latestAllowedDate)
    {
        if (transactionDate == default ||
            latestAllowedDate == default ||
            transactionDate > latestAllowedDate)
        {
            throw new InvalidOperationException(
                "Invalid reporting date.");
        }

        if (page < 1 || page > MaxPage)
        {
            throw new InvalidOperationException(
                "Invalid reporting page.");
        }

        return new RetrieveTransactionReportRequest
        {
            TransactionDate = transactionDate.ToString(
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture),

            Page = page,

            Locale = "tr",

            ConversationId = Guid.NewGuid().ToString("N")
        };
    }
}
