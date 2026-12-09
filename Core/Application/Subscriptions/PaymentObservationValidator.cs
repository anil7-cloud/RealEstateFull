namespace REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

internal static class PaymentObservationValidator
{
    internal static bool Verify(
        DateTime orderCreatedUtc,
        DateTime orderExpiresUtc,
        DateTime sessionCreatedUtc,
        DateTime sessionExpiresUtc,
        DateTime verifiedAtUtc,
        DateTime nowUtc)
    {
        if (orderCreatedUtc.Kind != DateTimeKind.Utc ||
            orderExpiresUtc.Kind != DateTimeKind.Utc ||
            sessionCreatedUtc.Kind != DateTimeKind.Utc ||
            sessionExpiresUtc.Kind != DateTimeKind.Utc ||
            verifiedAtUtc.Kind != DateTimeKind.Utc ||
            nowUtc.Kind != DateTimeKind.Utc)
            return false;

        return orderCreatedUtc < orderExpiresUtc &&
               sessionCreatedUtc < sessionExpiresUtc &&
               sessionCreatedUtc >= orderCreatedUtc &&
               sessionExpiresUtc <= orderExpiresUtc &&
               verifiedAtUtc >= sessionCreatedUtc &&
               verifiedAtUtc < sessionExpiresUtc &&
               verifiedAtUtc < orderExpiresUtc &&
               verifiedAtUtc <= nowUtc;
    }
}
