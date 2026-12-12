using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

public sealed class PaymentFulfillmentService
{
    private readonly AppDbContext _db;
    private readonly IPaymentVerifier _verifier;
    private readonly Microsoft.Extensions.Hosting.IHostEnvironment _environment;

    public PaymentFulfillmentService(
        AppDbContext db,
        IPaymentVerifier verifier,
        Microsoft.Extensions.Hosting.IHostEnvironment environment)
    {
        _db = db;
        _verifier = verifier;
        _environment = environment;
    }

    public async Task<bool> FulfillAsync(
        string orderNumber,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(orderNumber) ||
            orderNumber.Length > 64)
            return false;

        var verification = await _verifier.VerifyAsync(
            orderNumber,
            cancellationToken);

        if (verification is null ||
            !verification.IsVerified)
            return false;

        if (verification.OrderNumber != orderNumber ||
            string.IsNullOrWhiteSpace(verification.Provider) ||
            verification.Provider.Length > 32 ||
            string.IsNullOrWhiteSpace(
                verification.ProviderTransactionId) ||
            verification.ProviderTransactionId.Length > 128)
            return false;

        try
        {
            await using var transaction =
                await _db.Database.BeginTransactionAsync(
                    cancellationToken);

            var order = await _db.PaymentOrders
                .FirstOrDefaultAsync(
                    x => x.OrderNumber == orderNumber,
                    cancellationToken);

            if (order is null)
                return false;

            if (verification.AmountMinor != order.AmountMinor ||
                verification.Currency != order.Currency ||
                order.Currency != "TRY")
                return false;

            if (verification.Provider == "Iyzico" &&
                (order.PaymentEnvironment != "Sandbox" ||
                 _environment.EnvironmentName != "Development"))
                return false;

            if (order.Status == "Fulfilled")
            {
                return order.Provider == verification.Provider &&
                    order.ProviderTransactionId ==
                        verification.ProviderTransactionId &&
                    order.SubscriptionId.HasValue;
            }

            if (order.Status != "Pending" ||
                order.OrderType != "Subscription" ||
                order.Quantity != 1 ||
                order.AmountMinor <= 0)
                return false;

            var now = DateTime.UtcNow;

            if (verification.VerifiedAtUtc.HasValue)
            {
                var observation = verification.VerifiedAtUtc.Value;

                if (observation.Kind != DateTimeKind.Utc ||
                    observation < order.CreatedAt ||
                    observation > now ||
                    (verification.PaidAtUtc.HasValue &&
                     observation < verification.PaidAtUtc.Value))
                    return false;
            }

            if (verification.PaidAtUtc.HasValue)
            {
                var paidAt = verification.PaidAtUtc.Value;

                if (paidAt.Kind != DateTimeKind.Utc ||
                    paidAt < order.CreatedAt ||
                    paidAt > order.ExpiresAt ||
                    paidAt > now)
                    return false;
            }
            else
            {
                if (verification.Provider != "Iyzico" ||
                    !verification.VerifiedAtUtc.HasValue)
                    return false;

                var verifiedAt = verification.VerifiedAtUtc.Value;

                if (verifiedAt.Kind != DateTimeKind.Utc ||
                    verifiedAt < order.CreatedAt ||
                    verifiedAt >= order.ExpiresAt ||
                    verifiedAt > now)
                    return false;
            }

            var duplicate = await _db.PaymentOrders.AnyAsync(
                x => x.Id != order.Id &&
                     x.Provider == verification.Provider &&
                     x.ProviderTransactionId ==
                         verification.ProviderTransactionId,
                cancellationToken);

            if (duplicate)
                return false;

            var plan = SubscriptionPlans.Find(order.PlanCode);

            if (plan is null || plan.MonthlyPrice <= 0)
                return false;

            if (!await _db.Users.AnyAsync(
                    x => x.Id == order.UserId,
                    cancellationToken))
                return false;

            var activeSubscriptions = await _db.Subscriptions
                .Where(x => x.UserId == order.UserId &&
                            x.IsActive)
                .ToListAsync(cancellationToken);

            var validPaidSubscriptions = activeSubscriptions
                .Where(x => x.EndDate > now &&
                            x.PlanName != "Free")
                .ToList();

            // Preserve existing paid membership.
            // Cross-plan changes require a separate policy.
            if (validPaidSubscriptions.Any(
                    x => x.PlanName != plan.Code))
                return false;

            var startDate = now;

            foreach (var existing in validPaidSubscriptions)
            {
                if (existing.EndDate > startDate)
                    startDate = existing.EndDate;
            }

            var endDate = startDate.AddMonths(1);

            foreach (var existing in activeSubscriptions)
                existing.IsActive = false;

            var subscription = new Subscription
            {
                UserId = order.UserId,
                PlanName = plan.Code,
                Price = order.AmountMinor / 100m,
                StartDate = now,
                EndDate = endDate,
                IsActive = true,
                CreatedAt = now
            };

            _db.Subscriptions.Add(subscription);

            await _db.SaveChangesAsync(cancellationToken);

            order.Provider = verification.Provider;
            order.ProviderTransactionId =
                verification.ProviderTransactionId;

            order.SubscriptionId = subscription.Id;
            order.PaidAt = verification.PaidAtUtc;
            order.FulfilledAt = now;
            order.Status = "Fulfilled";

            if (verification.Provider == "Iyzico")
            {
                var session = await _db.PaymentCheckoutSessions
                    .SingleOrDefaultAsync(
                        x => x.PaymentOrderId == order.Id &&
                             x.UserId == order.UserId &&
                             x.Provider == "Iyzico",
                        cancellationToken);

                if (session is null ||
                    session.PaymentEnvironment !=
                        order.PaymentEnvironment ||
                    string.IsNullOrWhiteSpace(session.Token) ||
                    (session.Status != PaymentCheckoutStates.Ready &&
                     session.Status != PaymentCheckoutStates.ReviewRequired) ||
                    verification.PaidAtUtc < session.CreatedAt ||
                    verification.PaidAtUtc > session.ExpiresAt)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    _db.ChangeTracker.Clear();
                    return false;
                }

                if (!verification.PaidAtUtc.HasValue)
                {
                    var verifiedAt = verification.VerifiedAtUtc!.Value;

                    if (session.CreatedAt.Kind == DateTimeKind.Local ||
                        session.ExpiresAt.Kind == DateTimeKind.Local ||
                        order.CreatedAt.Kind == DateTimeKind.Local ||
                        order.ExpiresAt.Kind == DateTimeKind.Local ||
                        !PaymentObservationValidator.Verify(
                            DateTime.SpecifyKind(order.CreatedAt, DateTimeKind.Utc),
                            DateTime.SpecifyKind(order.ExpiresAt, DateTimeKind.Utc),
                            DateTime.SpecifyKind(session.CreatedAt, DateTimeKind.Utc),
                            DateTime.SpecifyKind(session.ExpiresAt, DateTimeKind.Utc),
                            verifiedAt,
                            now))
                    {
                        await transaction.RollbackAsync(cancellationToken);
                        _db.ChangeTracker.Clear();
                        return false;
                    }
                }

                if (session.Status == PaymentCheckoutStates.Ready)
                {
                    var transitioned = await _db
                        .Set<PaymentCheckoutSession>()
                        .Where(x =>
                            x.PaymentEnvironment == order.PaymentEnvironment &&
                            x.Id == session.Id &&
                            x.PaymentOrderId == order.Id &&
                            x.UserId == order.UserId &&
                            x.Provider == "Iyzico" &&
                            x.Status == PaymentCheckoutStates.Ready &&
                            x.Token == session.Token)
                        .ExecuteUpdateAsync(
                            setters => setters.SetProperty(
                                x => x.Status,
                                PaymentCheckoutStates.ReviewRequired),
                            cancellationToken);

                    if (transitioned != 1)
                    {
                        throw new InvalidOperationException(
                            "Checkout state transition failed.");
                    }

                    await _db.Entry(session)
                        .ReloadAsync(cancellationToken);
                }

                if (session.Status != PaymentCheckoutStates.ReviewRequired)
                {
                    throw new InvalidOperationException(
                        "Invalid checkout completion state.");
                }

                session.Status = PaymentCheckoutStates.Completed;
                session.CompletedAt = now;
                session.LastVerifiedAt = verification.VerifiedAtUtc ?? now;
            }

            if (order.PaymentEnvironment == "Production" &&
                order.Provider == "Iyzico" &&
                order.PaidAt.HasValue &&
                order.ContractRecipientVerifiedAtUtc.HasValue &&
                order.ContractRecipientVerifiedAtUtc.Value <= order.CreatedAt &&
                !string.IsNullOrWhiteSpace(order.ContractRecipientEmail))
            {
                var completedSession = _db.ChangeTracker
                    .Entries<PaymentCheckoutSession>()
                    .Any(x =>
                        x.Entity.PaymentOrderId == order.Id &&
                        x.Entity.UserId == order.UserId &&
                        x.Entity.PaymentEnvironment == "Production" &&
                        x.Entity.Status == PaymentCheckoutStates.Completed);

                var documents = await _db.LegalAcceptances
                    .AsNoTracking()
                    .Where(x =>
                        x.PaymentOrderId == order.Id &&
                        x.UserId == order.UserId)
                    .ToListAsync(cancellationToken);

                var required = new[]
                {
                    "Terms",
                    "DistanceSales",
                    "PreInformation"
                };

                if (completedSession &&
                    documents.Count == 3 &&
                    required.All(type =>
                        documents.Count(x => x.DocumentType == type) == 1) &&
                    documents.All(x =>
                        x.AcceptedAtUtc >= order.CreatedAt &&
                        x.AcceptedAtUtc <= order.PaidAt.Value) &&
                    !await _db.LegalEmailDeliveries.AnyAsync(
                        x => x.PaymentOrderId == order.Id,
                        cancellationToken))
                {
                    _db.LegalEmailDeliveries.Add(
                        new LegalEmailDelivery
                        {
                            PaymentOrderId = order.Id,
                            Status = "Pending",
                            Attempts = 0,
                            CreatedAtUtc = now,
                            NextAttemptAtUtc = now
                        });
                }
            }

            await _db.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return true;
        }
        catch
        {
            _db.ChangeTracker.Clear();
            throw;
        }
    }
}
