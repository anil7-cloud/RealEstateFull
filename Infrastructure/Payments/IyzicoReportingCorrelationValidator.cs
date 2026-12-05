using Iyzipay.Request.V2;
using Iyzipay.Model.V2.Transaction;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

internal static class IyzicoReportingCorrelationValidator
{
    internal static bool Verify(
        RetrieveTransactionDetailRequest? request,
        TransactionDetail? response)
    {
        if (request is null || response is null)
        {
            return false;
        }

        var correlationId = request.ConversationId;

        if (string.IsNullOrWhiteSpace(correlationId) ||
            correlationId.Length != 32 ||
            !Guid.TryParseExact(
                correlationId,
                "N",
                out var parsedId) ||
            parsedId == Guid.Empty)
        {
            return false;
        }

        if (!string.Equals(
                correlationId,
                parsedId.ToString("N"),
                StringComparison.Ordinal))
        {
            return false;
        }

        if (response.Status != "success")
        {
            return false;
        }

        return string.Equals(
            correlationId,
            response.ConversationId,
            StringComparison.Ordinal);
    }
}
