namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

internal static class IyzicoTokenExpirationValidator
{
    internal static bool TryCalculateExpiration(
        long? tokenExpireTime,
        DateTime requestStartedAtUtc,
        DateTime orderExpiresAtUtc,
        DateTime nowUtc,
        out DateTime expiresAtUtc)
    {
        expiresAtUtc = default;

        if (!tokenExpireTime.HasValue ||
            tokenExpireTime.Value <= 0 ||
            tokenExpireTime.Value > 86400)
        {
            return false;
        }

        if (requestStartedAtUtc.Kind != DateTimeKind.Utc ||
            orderExpiresAtUtc.Kind != DateTimeKind.Utc ||
            nowUtc.Kind != DateTimeKind.Utc ||
            requestStartedAtUtc > nowUtc ||
            orderExpiresAtUtc <= nowUtc)
        {
            return false;
        }

        DateTime providerExpiration;

        try
        {
            providerExpiration =
                requestStartedAtUtc.AddSeconds(
                    tokenExpireTime.Value);
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }

        var effectiveExpiration =
            providerExpiration < orderExpiresAtUtc
                ? providerExpiration
                : orderExpiresAtUtc;

        if (effectiveExpiration <= nowUtc)
        {
            return false;
        }

        expiresAtUtc = effectiveExpiration;

        return true;
    }
}
