namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

internal static class IyzicoStoredUtcValidator
{
    // Only for database fields known to be stored in UTC.
    internal static bool TryNormalize(
        DateTime value,
        out DateTime utc)
    {
        utc = default;

        if (value == default ||
            value == DateTime.MaxValue ||
            value.Kind == DateTimeKind.Local)
        {
            return false;
        }

        utc = DateTime.SpecifyKind(
            value,
            DateTimeKind.Utc);

        return true;
    }
}
