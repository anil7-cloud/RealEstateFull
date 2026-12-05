using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

internal static class IyzicoVerifiedPaymentTimeValidator
{
    internal static bool TryValidate(
        string? paymentTimestamp,
        PaymentOrder? order,
        PaymentCheckoutSession? session,
        DateTime nowUtc,
        out DateTime paidAtUtc)
    {
        paidAtUtc = default;

        if (!IyzicoVerificationContextValidator.Verify(
                order, session, nowUtc))
            return false;

        if (!IyzicoStoredUtcValidator.TryNormalize(
                order!.CreatedAt, out var orderCreated) ||
            !IyzicoStoredUtcValidator.TryNormalize(
                order.ExpiresAt, out var orderExpires) ||
            !IyzicoStoredUtcValidator.TryNormalize(
                session!.CreatedAt, out var sessionCreated) ||
            !IyzicoStoredUtcValidator.TryNormalize(
                session.ExpiresAt, out var sessionExpires))
            return false;

        var earliest = orderCreated > sessionCreated
            ? orderCreated
            : sessionCreated;

        var latest = orderExpires < sessionExpires
            ? orderExpires
            : sessionExpires;

        return IyzicoPaymentTimestampValidator.TryValidate(
            paymentTimestamp,
            earliest,
            latest,
            nowUtc,
            out paidAtUtc);
    }
}
