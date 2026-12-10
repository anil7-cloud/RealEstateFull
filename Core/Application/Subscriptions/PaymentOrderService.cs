using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

public sealed class PaymentOrderService
{
    private readonly AppDbContext _db;

    public PaymentOrderService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PaymentOrder> CreateSubscriptionOrderAsync(
        int userId,
        string planCode,
        CancellationToken cancellationToken = default)
    {
        if (userId <= 0)
            throw new UnauthorizedAccessException();

        var plan = SubscriptionPlans.Find(planCode);

        if (plan is null || plan.MonthlyPrice <= 0)
            throw new ArgumentException(
                "Geçersiz ücretli üyelik paketi.");

        var userExists = await _db.Users
            .AnyAsync(
                x => x.Id == userId,
                cancellationToken);

        if (!userExists)
            throw new UnauthorizedAccessException();

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                cancellationToken);

        var now = DateTime.UtcNow;

        var hasIncompatibleSubscription =
            await _db.Subscriptions.AnyAsync(
                x => x.UserId == userId &&
                     x.IsActive &&
                     x.EndDate > now &&
                     x.PlanName != "Free" &&
                     x.PlanName != plan.Code,
                cancellationToken);

        if (hasIncompatibleSubscription)
        {
            throw new ArgumentException(
                "Active paid subscription requires a compatible plan.");
        }

        var existingPendingOrder = await _db.PaymentOrders
            .AsNoTracking()
            .Where(x =>
                x.UserId == userId &&
                x.OrderType == "Subscription" &&
                x.PlanCode == plan.Code &&
                x.Status == "Pending" &&
                x.ExpiresAt > now)
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (existingPendingOrder is not null)
        {
            await transaction.CommitAsync(
                cancellationToken);

            return existingPendingOrder;
        }

        var rateLimitStart = now.AddHours(-1);

        var recentOrderCount =
            await _db.PaymentOrders.CountAsync(
                x => x.UserId == userId &&
                     x.OrderType == "Subscription" &&
                     x.CreatedAt >= rateLimitStart,
                cancellationToken);

        if (recentOrderCount >= 10)
        {
            throw new ArgumentException(
                "Hourly subscription order limit reached.");
        }



        var amountMinor = checked(
            (long)(plan.MonthlyPrice * 100m));

        var recipientUser = await _db.Users
            .AsNoTracking()
            .SingleAsync(x => x.Id == userId, cancellationToken);

        var recipientVerified =
            recipientUser.EmailVerifiedAtUtc.HasValue &&
            recipientUser.EmailVerifiedAtUtc.Value <= now &&
            !string.IsNullOrWhiteSpace(recipientUser.VerifiedEmail) &&
            recipientUser.Email == recipientUser.VerifiedEmail &&
            recipientUser.Email.Length <= 254 &&
            !recipientUser.Email.Any(char.IsControl) &&
            System.Net.Mail.MailAddress.TryCreate(
                recipientUser.Email, out var recipientAddress) &&
            recipientAddress.Address == recipientUser.Email;

        var order = new PaymentOrder
        {
            OrderNumber = Guid.NewGuid().ToString("N"),
            UserId = userId,
            OrderType = "Subscription",
            PaymentEnvironment = "Unknown",
            ContractRecipientEmail = recipientVerified
                ? recipientUser.VerifiedEmail : null,
            ContractRecipientVerifiedAtUtc = recipientVerified
                ? recipientUser.EmailVerifiedAtUtc : null,
            PlanCode = plan.Code,
            AmountMinor = amountMinor,
            Currency = "TRY",
            Status = "Pending",
            Quantity = 1,
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(30)
        };

        _db.PaymentOrders.Add(order);

        await _db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(
            cancellationToken);

        return order;
    }

    public async Task<PaymentOrder?> GetUserOrderAsync(
        int userId,
        string orderNumber,
        CancellationToken cancellationToken = default)
    {
        if (userId <= 0 ||
            string.IsNullOrWhiteSpace(orderNumber))
            return null;

        return await _db.PaymentOrders
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.UserId == userId &&
                     x.OrderNumber == orderNumber,
                cancellationToken);
    }

    public async Task<List<PaymentOrder>> GetUserOrdersAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        if (userId <= 0)
            throw new UnauthorizedAccessException();

        return await _db.PaymentOrders
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Take(100)
            .ToListAsync(cancellationToken);
    }
}
