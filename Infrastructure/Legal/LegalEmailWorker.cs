using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Infrastructure.Legal;

public sealed class LegalEmailWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly IConfiguration _configuration;
    private readonly ILogger<LegalEmailWorker> _logger;

    public LegalEmailWorker(
        IServiceScopeFactory scopes,
        IConfiguration configuration,
        ILogger<LegalEmailWorker> logger)
    {
        _scopes = scopes;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        using var timer =
            new PeriodicTimer(TimeSpan.FromMinutes(1));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var options = _configuration
                    .GetSection("LegalEmail")
                    .Get<LegalEmailOptions>();

                if (options?.IsReady == true &&
                    _configuration["Iyzico:Mode"] == "Production" &&
                    _configuration.GetValue<bool>("Iyzico:Enabled"))
                {
                    await ProcessAsync(stoppingToken);
                }
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    "Legal email worker error: {ErrorType}",
                    ex.GetType().Name);
            }

            if (!await timer.WaitForNextTickAsync(stoppingToken))
                break;
        }
    }

    private async Task ProcessAsync(CancellationToken ct)
    {
        await using var scope = _scopes.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var sender = scope.ServiceProvider
            .GetRequiredService<LegalEmailService>();

        var now = DateTime.UtcNow;

        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT OR IGNORE INTO LegalEmailDeliveries
            (
                PaymentOrderId,
                Status,
                Attempts,
                CreatedAtUtc,
                NextAttemptAtUtc
            )
            SELECT
                p.Id,
                'Pending',
                0,
                {now},
                {now}
            FROM PaymentOrders p
            WHERE p.Status = 'Fulfilled'
                AND p.Provider = 'Iyzico'
                AND p.SubscriptionId IS NOT NULL
                AND p.PaidAt IS NOT NULL
                AND p.FulfilledAt IS NOT NULL
                AND p.ProviderTransactionId IS NOT NULL
                AND NOT EXISTS
                (
                    SELECT 1
                    FROM LegalEmailDeliveries e
                    WHERE e.PaymentOrderId = p.Id
                )
                AND
                (
                    SELECT COUNT(*)
                    FROM LegalAcceptances a
                    WHERE a.PaymentOrderId = p.Id
                        AND a.UserId = p.UserId
                        AND a.DocumentType IN
                        (
                            'Terms',
                            'DistanceSales',
                            'PreInformation'
                        )
                ) = 3
            ORDER BY p.Id
            LIMIT 50
            """, ct);

        await db.LegalEmailDeliveries
            .Where(x =>
                x.Status == "Sending" &&
                x.LeaseUntilUtc <= now &&
                x.Attempts >= 5)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Status, "Failed")
                .SetProperty(x => x.LeaseToken, (string?)null)
                .SetProperty(x => x.LeaseUntilUtc, (DateTime?)null),
                ct);

        var candidates = await db.LegalEmailDeliveries
            .AsNoTracking()
            .Where(x =>
                x.Attempts < 5 &&
                (
                    (x.Status == "Pending" &&
                     x.NextAttemptAtUtc <= now) ||
                    (x.Status == "Sending" &&
                     x.LeaseUntilUtc <= now)
                ))
            .OrderBy(x => x.NextAttemptAtUtc)
            .Take(5)
            .ToListAsync(ct);

        foreach (var item in candidates)
        {
            ct.ThrowIfCancellationRequested();

            var claimTime = DateTime.UtcNow;
            var lease = Guid.NewGuid().ToString("N");
            var leaseUntil = claimTime.AddMinutes(10);

            var claimed = await db.LegalEmailDeliveries
                .Where(x =>
                    x.PaymentOrderId == item.PaymentOrderId &&
                    x.Attempts < 5 &&
                    (
                        (x.Status == "Pending" &&
                         x.NextAttemptAtUtc <= claimTime) ||
                        (x.Status == "Sending" &&
                         x.LeaseUntilUtc <= claimTime)
                    ))
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.Status, "Sending")
                    .SetProperty(x => x.Attempts, x => x.Attempts + 1)
                    .SetProperty(x => x.LeaseToken, lease)
                    .SetProperty(x => x.LeaseUntilUtc, leaseUntil),
                    ct);

            if (claimed != 1)
                continue;

            bool sent = false;

            try
            {
                sent = await sender.SendAsync(
                    item.PaymentOrderId, ct);
            }
            catch (OperationCanceledException)
                when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    "Legal email delivery error: {ErrorType}",
                    ex.GetType().Name);
            }

            var attempt = item.Attempts + 1;

            var status = sent
                ? "Sent"
                : attempt >= 5
                    ? "Failed"
                    : "Pending";

            var finished = DateTime.UtcNow;

            var nextAttempt = finished.AddMinutes(
                Math.Min(60, Math.Pow(2, attempt) * 5));

            DateTime? sentAt = sent ? finished : null;

            await db.LegalEmailDeliveries
                .Where(x =>
                    x.PaymentOrderId == item.PaymentOrderId &&
                    x.LeaseToken == lease &&
                    x.Status == "Sending")
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.Status, status)
                    .SetProperty(x => x.SentAtUtc, sentAt)
                    .SetProperty(x => x.NextAttemptAtUtc, nextAttempt)
                    .SetProperty(x => x.LeaseToken, (string?)null)
                    .SetProperty(x => x.LeaseUntilUtc, (DateTime?)null),
                    ct);
        }
    }
}
