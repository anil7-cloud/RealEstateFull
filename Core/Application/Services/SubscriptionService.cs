using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Core.Application.Services;

public class SubscriptionService
{
    private readonly AppDbContext _context;

    public SubscriptionService(AppDbContext context)
    {
        _context = context;
    }

    [Obsolete("Use verified payment fulfillment instead.")]
    public Task<Subscription> CreateSubscription(
        int userId,
        string planName,
        decimal price,
        int durationDays)
    {
        throw new InvalidOperationException(
            "Direct subscription activation is disabled.");
    }

    public async Task<Subscription?> GetSubscriptionById(int id)
    {
        return await _context.Subscriptions
            .FirstOrDefaultAsync(x => x.Id == id);
    }

}
