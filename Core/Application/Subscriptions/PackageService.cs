using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

public sealed class PackageService
{
    private readonly AppDbContext _db;

    public PackageService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Subscription?> GetActiveSubscriptionAsync(
        int userId)
    {
        var now = DateTime.UtcNow;

        return await _db.Subscriptions
            .AsNoTracking()
            .Where(x =>
                x.UserId == userId &&
                x.IsActive &&
                x.StartDate <= now &&
                x.EndDate > now)
            .OrderByDescending(x => x.StartDate)
            .ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync();
    }

    public async Task<SubscriptionPlan> GetCurrentPlanAsync(
        int userId)
    {
        var subscription =
            await GetActiveSubscriptionAsync(userId);

        return SubscriptionPlans.Find(subscription?.PlanName)
            ?? SubscriptionPlans.Free;
    }

    public async Task<bool> ActivateFreeAsync(int userId)
    {
        if (userId <= 0)
            return false;

        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        if (!await _db.Users.AnyAsync(x => x.Id == userId))
            return false;

        var now = DateTime.UtcNow;

        var subscriptions = await _db.Subscriptions
            .Where(x => x.UserId == userId && x.IsActive)
            .ToListAsync();

        if (subscriptions.Any(x =>
            x.StartDate <= now &&
            x.EndDate > now &&
            x.PlanName != "Free"))
        {
            return false;
        }

        if (subscriptions.Any(x =>
            x.PlanName == "Free" &&
            x.StartDate <= now &&
            x.EndDate > now))
        {
            return true;
        }

        foreach (var item in subscriptions)
            item.IsActive = false;

        _db.Subscriptions.Add(new Subscription
        {
            UserId = userId,
            PlanName = "Free",
            Price = 0m,
            StartDate = now,
            EndDate = DateTime.MaxValue,
            IsActive = true,
            CreatedAt = now
        });

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return true;
    }

    public async Task<bool> CanUseAiMatchingAsync(int userId)
        => (await GetCurrentPlanAsync(userId)).AiMatching;

    public async Task<bool> CanUseAdvancedCrmAsync(int userId)
        => (await GetCurrentPlanAsync(userId)).AdvancedCrm;

    public async Task<bool> CanUseSalesAutomationAsync(int userId)
        => (await GetCurrentPlanAsync(userId)).SalesAutomation;

    public async Task<bool> CanUseVirtualTourAsync(int userId)
        => (await GetCurrentPlanAsync(userId)).VirtualTour;

    public async Task<bool> CanUseAdvancedAiAsync(int userId)
        => (await GetCurrentPlanAsync(userId)).AdvancedAi;
}
