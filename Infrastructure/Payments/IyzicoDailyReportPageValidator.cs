using System.Globalization;
using Iyzipay.Request.V2;
using Iyzipay.Model.V2.Transaction;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

internal static class IyzicoDailyReportPageValidator
{
    internal static bool Verify(
        RetrieveTransactionReportRequest? request,
        TransactionReport? response)
    {
        if (request is null || response is null)
            return false;

        if (!DateOnly.TryParseExact(
                request.TransactionDate,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var reportDate) ||
            reportDate == default)
            return false;

        if (request.Locale != "tr")
            return false;

        if (request.Page < 1 ||
            request.Page >
                IyzicoDailyReportRequestFactory.MaxPage)
            return false;

        var correlationId = request.ConversationId;

        if (string.IsNullOrWhiteSpace(correlationId) ||
            correlationId.Length != 32 ||
            !Guid.TryParseExact(
                correlationId, "N", out var parsedId) ||
            parsedId == Guid.Empty ||
            correlationId != parsedId.ToString("N"))
            return false;

        if (response.Status != "success")
            return false;

        if (!string.Equals(
                correlationId,
                response.ConversationId,
                StringComparison.Ordinal))
            return false;

        if (response.CurrentPage != request.Page)
            return false;

        if (response.TotalPageCount is not int totalPages ||
            totalPages < 1 ||
            totalPages >
                IyzicoDailyReportRequestFactory.MaxPage ||
            request.Page > totalPages)
            return false;

        if (response.Transactions is null)
            return false;

        foreach (var transaction in response.Transactions)
        {
            if (transaction is null)
                return false;
        }

        return true;
    }
}
