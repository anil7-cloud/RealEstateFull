using System.Globalization;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

internal static class IyzicoPaymentTimestampValidator
{
    private static readonly string[] Formats =
    {
        "yyyy-MM-dd'T'HH:mm:ss'Z'",
        "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'"
    };

    internal static bool TryValidate(
        string? timestamp,
        DateTime orderCreatedAtUtc,
        DateTime orderExpiresAtUtc,
        DateTime nowUtc,
        out DateTime paidAtUtc)
    {
        paidAtUtc = default;

        if (string.IsNullOrWhiteSpace(timestamp) ||
            timestamp.Length > 28)
        {
            return false;
        }

        if (orderCreatedAtUtc.Kind != DateTimeKind.Utc ||
            orderExpiresAtUtc.Kind != DateTimeKind.Utc ||
            nowUtc.Kind != DateTimeKind.Utc)
        {
            return false;
        }

        if (orderCreatedAtUtc >= orderExpiresAtUtc ||
            orderCreatedAtUtc > nowUtc)
        {
            return false;
        }

        if (!DateTimeOffset.TryParseExact(
                timestamp,
                Formats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal |
                DateTimeStyles.AdjustToUniversal,
                out var parsed))
        {
            return false;
        }

        var candidate = parsed.UtcDateTime;

        if (candidate < orderCreatedAtUtc ||
            candidate > orderExpiresAtUtc ||
            candidate > nowUtc)
        {
            return false;
        }

        paidAtUtc = candidate;

        return true;
    }
}
