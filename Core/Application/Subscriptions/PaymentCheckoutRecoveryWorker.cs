using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

public sealed class PaymentCheckoutRecoveryWorker
    : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;

    private readonly TimeProvider _timeProvider;

    private readonly ILogger<PaymentCheckoutRecoveryWorker>
        _logger;

    public PaymentCheckoutRecoveryWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<PaymentCheckoutRecoveryWorker> logger,
        TimeProvider? timeProvider = null)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "Checkout periodic recovery worker started.");

        using var timer = new PeriodicTimer(
            TimeSpan.FromSeconds(60),
            _timeProvider);

        try
        {
            while (await timer.WaitForNextTickAsync(
                stoppingToken))
            {
                try
                {
                    await using var scope =
                        _scopeFactory.CreateAsyncScope();

                    var recoveryService =
                        scope.ServiceProvider
                            .GetRequiredService<
                                PaymentCheckoutRecoveryService>();

                    using var timeout =
                        CancellationTokenSource
                            .CreateLinkedTokenSource(
                                stoppingToken);

                    timeout.CancelAfter(
                        TimeSpan.FromSeconds(15));

                    var recovered =
                        await recoveryService
                            .RecoverStaleAsync(
                                timeout.Token);

                    if (recovered > 0)
                    {
                        _logger.LogInformation(
                            "Periodic checkout recovery: " +
                            "Recovered={Count}",
                            recovered);
                    }
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception)
                {
                    _logger.LogWarning(
                        "Periodic checkout recovery failed. " +
                        "Existing protections remain active.");
                }
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            // Normal application shutdown.
        }
        finally
        {
            _logger.LogInformation(
                "Checkout periodic recovery worker stopped.");
        }
    }
}
