using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

public sealed record PropertyQuotaResult(
    string PlanCode,
    string PlanName,
    int? AnnualLimit,
    int Used,
    int? Remaining,
    DateTime PeriodStart,
    DateTime PeriodEnd,
    bool CanPublish
);

public sealed class PropertyQuotaService
{
    private readonly AppDbContext _db;
    private readonly PackageService _packages;

    public PropertyQuotaService(
        AppDbContext db,
        PackageService packages)
    {
        _db = db;
        _packages = packages;
    }

    public async Task<PropertyQuotaResult> GetQuotaAsync(
        int userId)
    {
        var user = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == userId);

        if (user == null)
            throw new InvalidOperationException(
                "Kullanıcı bulunamadı.");

        var plan = await _packages.GetCurrentPlanAsync(userId);

        var now = DateTime.UtcNow;
        var registeredAt = user.CreatedAt;

        var years = Math.Max(
            0, now.Year - registeredAt.Year);

        var periodStart = registeredAt.AddYears(years);

        if (periodStart > now && years > 0)
        {
            years--;
            periodStart = registeredAt.AddYears(years);
        }

        var periodEnd = registeredAt.AddYears(years + 1);

        var used = await _db.PropertyPublicationUsages
            .AsNoTracking()
            .CountAsync(x =>
                x.UserId == userId &&
                x.CreatedAt >= periodStart &&
                x.CreatedAt < periodEnd);

        int? remaining = plan.PropertyLimit.HasValue
            ? Math.Max(0, plan.PropertyLimit.Value - used)
            : null;

        bool canPublish =
            !plan.PropertyLimit.HasValue ||
            used < plan.PropertyLimit.Value;

        return new PropertyQuotaResult(
            plan.Code,
            plan.Name,
            plan.PropertyLimit,
            used,
            remaining,
            periodStart,
            periodEnd,
            canPublish
        );
    }
}
