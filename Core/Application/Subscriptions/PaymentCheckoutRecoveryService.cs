using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

public sealed class PaymentCheckoutRecoveryService
{
    private readonly AppDbContext _db;

    public PaymentCheckoutRecoveryService(
        AppDbContext db)
    {
        _db = db;
    }

    internal async Task<int> RecoverStaleAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var now = DateTime.UtcNow;
        var cutoff = now.AddMinutes(-5);

        return await _db.PaymentCheckoutSessions
            .Where(x =>
                x.Provider == "Iyzico" &&
                (
                    (x.Status == PaymentCheckoutStates.Initializing &&
                     x.CreatedAt <= cutoff)
                    ||
                    (x.Status == PaymentCheckoutStates.Ready &&
                     x.ExpiresAt <= now)
                ))
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    x => x.Status,
                    PaymentCheckoutStates.ReviewRequired),
                cancellationToken);
    }
}
