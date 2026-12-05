using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

public sealed class PaymentCheckoutSessionService
{
    private readonly AppDbContext _db;

    public PaymentCheckoutSessionService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PaymentCheckoutSession> ReserveAsync(
        int userId,
        string orderNumber,
        CancellationToken cancellationToken = default)
    {
        if (userId <= 0)
            throw new UnauthorizedAccessException();

        if (string.IsNullOrWhiteSpace(orderNumber) ||
            orderNumber.Length > 64)
        {
            throw new ArgumentException(
                "Invalid order number.");
        }

        try
        {
            await using var transaction =
                await _db.Database.BeginTransactionAsync(
                    cancellationToken);

            var now = DateTime.UtcNow;

            var order = await _db.PaymentOrders
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.UserId == userId &&
                         x.OrderNumber == orderNumber,
                    cancellationToken);

            if (order is null)
                throw new UnauthorizedAccessException();

            if (order.Status != "Pending" ||
                order.OrderType != "Subscription" ||
                order.Currency != "TRY" ||
                order.Quantity != 1 ||
                order.AmountMinor <= 0 ||
                order.ExpiresAt <= now)
            {
                throw new InvalidOperationException(
                    "Order is not payable.");
            }

            var plan = SubscriptionPlans.Find(
                order.PlanCode);

            if (plan is null ||
                plan.MonthlyPrice <= 0 ||
                order.AmountMinor !=
                    checked((long)(plan.MonthlyPrice * 100m)))
            {
                throw new InvalidOperationException(
                    "Order price or plan is invalid.");
            }

            var userExists = await _db.Users.AnyAsync(
                x => x.Id == userId,
                cancellationToken);

            if (!userExists)
                throw new UnauthorizedAccessException();

            var incompatibleSubscription =
                await _db.Subscriptions.AnyAsync(
                    x => x.UserId == userId &&
                         x.IsActive &&
                         x.EndDate > now &&
                         x.PlanName != "Free" &&
                         x.PlanName != plan.Code,
                    cancellationToken);

            if (incompatibleSubscription)
            {
                throw new InvalidOperationException(
                    "Incompatible active subscription.");
            }

            var existingSession =
                await _db.PaymentCheckoutSessions
                    .AsNoTracking()
                    .AnyAsync(
                        x => x.PaymentOrderId == order.Id,
                        cancellationToken);

            if (existingSession)
            {
                throw new InvalidOperationException(
                    "Order already has a checkout session.");
            }

            var activeSession =
                await _db.PaymentCheckoutSessions
                    .AsNoTracking()
                    .AnyAsync(
                        x => x.UserId == userId &&
                            (x.Status == "Initializing" ||
                             x.Status == "Ready" ||
                             x.Status == "ReviewRequired"),
                        cancellationToken);

            if (activeSession)
            {
                throw new InvalidOperationException(
                    "User already has an active checkout.");
            }

            var session = new PaymentCheckoutSession
            {
                PaymentOrderId = order.Id,
                UserId = userId,
                Provider = "Iyzico",
                ConversationId =
                    Guid.NewGuid().ToString("N"),
                Status = "Initializing",
                CreatedAt = now,
                ExpiresAt = order.ExpiresAt
            };

            _db.PaymentCheckoutSessions.Add(session);

            await _db.SaveChangesAsync(
                cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);

            return session;
        }
        catch
        {
            _db.ChangeTracker.Clear();
            throw;
        }
    }
}
