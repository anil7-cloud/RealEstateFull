using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

internal static class IyzicoVerificationContextValidator
{
    internal static bool Verify(
        PaymentOrder? order,
        PaymentCheckoutSession? session,
        DateTime nowUtc)
    {
        if (order is null || session is null)
            return false;

        if (nowUtc.Kind != DateTimeKind.Utc)
            return false;

        if (order.Id <= 0 ||
            order.UserId <= 0 ||
            session.Id <= 0)
            return false;

        if (session.PaymentOrderId != order.Id ||
            session.UserId != order.UserId)
            return false;

        if (order.Status != "Pending" ||
            order.OrderType != "Subscription" ||
            order.Currency != "TRY" ||
            order.Quantity != 1 ||
            order.AmountMinor <= 0)
            return false;

        if (session.Provider != "Iyzico")
            return false;

        if (session.Status != "Ready" &&
            session.Status != "ReviewRequired")
            return false;

        if (string.IsNullOrWhiteSpace(order.OrderNumber) ||
            order.OrderNumber.Length > 64 ||
            string.IsNullOrWhiteSpace(session.Token) ||
            session.Token.Length > 512 ||
            string.IsNullOrWhiteSpace(session.ConversationId) ||
            session.ConversationId.Length > 128)
            return false;

        if (!IyzicoStoredUtcValidator.TryNormalize(
                order.CreatedAt, out var orderCreated) ||
            !IyzicoStoredUtcValidator.TryNormalize(
                order.ExpiresAt, out var orderExpires) ||
            !IyzicoStoredUtcValidator.TryNormalize(
                session.CreatedAt, out var sessionCreated) ||
            !IyzicoStoredUtcValidator.TryNormalize(
                session.ExpiresAt, out var sessionExpires))
            return false;

        if (orderCreated >= orderExpires ||
            sessionCreated >= sessionExpires ||
            sessionCreated < orderCreated ||
            sessionCreated > nowUtc ||
            sessionExpires > orderExpires ||
            nowUtc >= orderExpires ||
            nowUtc >= sessionExpires)
            return false;

        return true;
    }
}
