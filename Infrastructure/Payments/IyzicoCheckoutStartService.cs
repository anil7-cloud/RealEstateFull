using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using REAL_ESTATE_CLEAN.Core.Persistence;
using REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

public sealed class IyzicoCheckoutStartService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IyzicoOptionsFactory _optionsFactory;
    private readonly IyzicoCallbackOptions _callbackOptions;

    public IyzicoCheckoutStartService(
        IServiceScopeFactory scopeFactory,
        IyzicoOptionsFactory optionsFactory,
        IyzicoCallbackOptions callbackOptions)
    {
        _scopeFactory = scopeFactory;
        _optionsFactory = optionsFactory;
        _callbackOptions = callbackOptions;
    }

    internal Task? LateRecoveryCompletion { get; private set; }

    internal async Task<string> StartAsync(
        int userId,
        string orderNumber,
        PaymentBillingDetails billing,
        IPAddress buyerIp,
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

        ArgumentNullException.ThrowIfNull(buyerIp);

        PaymentBillingValidator.Validate(billing);

        cancellationToken.ThrowIfCancellationRequested();

        var options = _optionsFactory.Create();

        await using (var environmentScope =
            _scopeFactory.CreateAsyncScope())
        {
            var environment = environmentScope.ServiceProvider
                .GetRequiredService<
                    Microsoft.Extensions.Hosting.IHostEnvironment>();

            if (options.BaseUrl == "https://sandbox-api.iyzipay.com" &&
                environment.EnvironmentName != "Development")
            {
                throw new InvalidOperationException(
                    "Sandbox checkout requires Development environment.");
            }
        }

        var callbackUrl =
            _callbackOptions.GetCallbackUrl();

        await using var scope =
            _scopeFactory.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var sessionService = scope.ServiceProvider
            .GetRequiredService<PaymentCheckoutSessionService>();

        var lifecycle = scope.ServiceProvider
            .GetRequiredService<PaymentCheckoutLifecycleService>();

        var gateway = scope.ServiceProvider
            .GetRequiredService<IIyzicoCheckoutGateway>();

        var user = await db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == userId,
                cancellationToken);

        if (user is null)
            throw new UnauthorizedAccessException();

        // Verify order ownership before validating buyer profile.
        var ownsOrder = await db.PaymentOrders
            .AsNoTracking()
            .AnyAsync(
                x => x.UserId == userId &&
                     x.OrderNumber == orderNumber,
                cancellationToken);

        if (!ownsOrder)
            throw new UnauthorizedAccessException();

        var configuration = scope.ServiceProvider
            .GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>();

        if (Microsoft.Extensions.Configuration.ConfigurationBinder
                .GetValue<bool>(
                    configuration, "Legal:RequireCheckoutAcceptance") ||
            configuration["Iyzico:Mode"] == "Production" ||
            options.BaseUrl == "https://api.iyzipay.com")
        {
            var legalOrder = await db.PaymentOrders
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.UserId == userId &&
                         x.OrderNumber == orderNumber,
                    cancellationToken);

            var legalGuard = scope.ServiceProvider
                .GetRequiredService<
                    REAL_ESTATE_CLEAN.Infrastructure.Legal.LegalCheckoutGuard>();

            if (legalOrder is null ||
                !await legalGuard.VerifyAsync(
                    userId, legalOrder.Id, cancellationToken))
                throw new InvalidOperationException(
                    "Required legal acceptance is missing.");
        }

        // Validate buyer profile before reserving a checkout.
        if (string.IsNullOrWhiteSpace(user.FirstName) ||
            string.IsNullOrWhiteSpace(user.LastName) ||
            string.IsNullOrWhiteSpace(user.PhoneNumber) ||
            string.IsNullOrWhiteSpace(user.Email))
        {
            throw new ArgumentException(
                "Buyer profile is incomplete.");
        }

        if (!System.Net.Mail.MailAddress.TryCreate(
                user.Email, out var buyerEmail) ||
            !string.Equals(
                buyerEmail.Address,
                user.Email,
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "Buyer email is invalid.");
        }

        if (user.FirstName.Any(char.IsControl) ||
            user.LastName.Any(char.IsControl) ||
            user.PhoneNumber.Any(char.IsControl) ||
            user.Email.Any(char.IsControl))
        {
            throw new ArgumentException(
                "Buyer profile contains invalid characters.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        var session = await sessionService.ReserveAsync(
            userId,
            orderNumber,
            cancellationToken);

        string? verifiedRecoveryToken = null;

        Task<Iyzipay.Model.CheckoutFormInitialize>?
            lateGatewayTask = null;

        try
        {
            var order = await db.PaymentOrders
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.Id == session.PaymentOrderId &&
                         x.UserId == userId &&
                         x.OrderNumber == orderNumber,
                    cancellationToken);

            if (order is null)
                throw new InvalidOperationException();

            if (options.BaseUrl != "https://sandbox-api.iyzipay.com")
                throw new InvalidOperationException(
                    "Production checkout remains disabled.");

            await using (var environmentTransaction =
                await db.Database.BeginTransactionAsync(cancellationToken))
            {
                var updatedOrder = await db.PaymentOrders
                    .Where(x =>
                        x.Id == order.Id &&
                        x.UserId == userId &&
                        x.Status == "Pending" &&
                        (x.PaymentEnvironment == "Unknown" ||
                         x.PaymentEnvironment == "Sandbox"))
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(x => x.PaymentEnvironment, "Sandbox"),
                        cancellationToken);

                var updatedSession = await db.PaymentCheckoutSessions
                    .Where(x =>
                        x.Id == session.Id &&
                        x.PaymentOrderId == order.Id &&
                        x.UserId == userId &&
                        x.Status == "Initializing" &&
                        x.PaymentEnvironment == "Unknown")
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(x => x.PaymentEnvironment, "Sandbox"),
                        cancellationToken);

                if (updatedOrder != 1 || updatedSession != 1)
                    throw new InvalidOperationException(
                        "Payment environment could not be secured.");

                await environmentTransaction.CommitAsync(cancellationToken);
            }

            order.PaymentEnvironment = "Sandbox";
            session.PaymentEnvironment = "Sandbox";

            var request = IyzicoCheckoutRequestFactory.Create(
                order,
                session,
                user,
                billing,
                callbackUrl,
                buyerIp);

            cancellationToken.ThrowIfCancellationRequested();

            var requestStartedAtUtc = DateTime.UtcNow;

            var gatewayTask = gateway.InitializeAsync(request);

            Iyzipay.Model.CheckoutFormInitialize response;

            try
            {
                response = await gatewayTask.WaitAsync(
                    TimeSpan.FromSeconds(30),
                    cancellationToken);
            }
            catch
            {
                // Recover the response after review state is confirmed.
                lateGatewayTask = gatewayTask;

                // Observe failures even if database recovery fails.
                _ = gatewayTask.ContinueWith(
                    task =>
                    {
                        _ = task.Exception;
                    },
                    CancellationToken.None,
                    TaskContinuationOptions.OnlyOnFaulted |
                    TaskContinuationOptions.ExecuteSynchronously,
                    TaskScheduler.Default);

                throw;
            }

            if (!IyzicoInitializeResponseValidator.Verify(
                    response,
                    session.ConversationId,
                    options.SecretKey))
            {
                throw new InvalidOperationException(
                    "Invalid payment initialization response.");
            }

            // Retain only a cryptographically verified token.
            verifiedRecoveryToken = response.Token;

            var orderExpiresAtUtc = order.ExpiresAt.Kind ==
                DateTimeKind.Unspecified
                    ? DateTime.SpecifyKind(
                        order.ExpiresAt,
                        DateTimeKind.Utc)
                    : order.ExpiresAt;

            if (!IyzicoTokenExpirationValidator
                .TryCalculateExpiration(
                    response.TokenExpireTime,
                    requestStartedAtUtc,
                    orderExpiresAtUtc,
                    DateTime.UtcNow,
                    out var effectiveExpiresAtUtc))
            {
                throw new InvalidOperationException(
                    "Checkout token expiration is invalid.");
            }

            if (!IyzicoPaymentPageValidator.Verify(
                    response.PaymentPageUrl,
                    response.Token,
                    options.BaseUrl == "https://api.iyzipay.com"
                        ? "Production"
                        : "Sandbox"))
            {
                throw new InvalidOperationException(
                    "Invalid payment page.");
            }

            cancellationToken.ThrowIfCancellationRequested();

            var ready = await lifecycle.MarkReadyAsync(
                session.Id,
                session.ConversationId,
                response.Token!,
                effectiveExpiresAtUtc,
                cancellationToken);

            if (!ready)
            {
                throw new InvalidOperationException(
                    "Checkout could not be prepared.");
            }

            if (effectiveExpiresAtUtc <= DateTime.UtcNow)
            {
                throw new InvalidOperationException(
                    "Checkout token has expired.");
            }

            return response.PaymentPageUrl!;
        }
        catch
        {
            try
            {
                await using var recoveryScope =
                    _scopeFactory.CreateAsyncScope();

                var recoveryLifecycle =
                    recoveryScope.ServiceProvider
                        .GetRequiredService<
                            PaymentCheckoutLifecycleService>();

                using var recoveryTimeout =
                    new CancellationTokenSource(
                        TimeSpan.FromSeconds(10));

                var reviewMarked =
                    await recoveryLifecycle.MarkReviewRequiredAsync(
                        session.Id,
                        session.ConversationId,
                        recoveryTimeout.Token);

                if (!reviewMarked)
                {
                    var recoveryDb = recoveryScope.ServiceProvider
                        .GetRequiredService<AppDbContext>();

                    var alreadyInReview =
                        await recoveryDb.PaymentCheckoutSessions
                            .AsNoTracking()
                            .AnyAsync(
                                x => x.Id == session.Id &&
                                     x.UserId == userId &&
                                     x.PaymentOrderId ==
                                         session.PaymentOrderId &&
                                     x.Provider == "Iyzico" &&
                                     x.ConversationId ==
                                         session.ConversationId &&
                                     x.Status ==
                                         PaymentCheckoutStates.ReviewRequired,
                                recoveryTimeout.Token);

                    if (!alreadyInReview)
                    {
                        throw new InvalidOperationException(
                            "Checkout recovery state could not be confirmed.");
                    }
                }
                if (verifiedRecoveryToken is not null)
                {
                    var tokenStored =
                        await recoveryLifecycle
                            .StoreVerifiedReviewTokenAsync(
                                session.Id,
                                session.ConversationId,
                                verifiedRecoveryToken,
                                recoveryTimeout.Token);

                    if (!tokenStored)
                    {
                        throw new InvalidOperationException(
                            "Verified recovery token could not be stored.");
                    }
                }
            }
            catch
            {
                throw new InvalidOperationException(
                    "Checkout recovery requires investigation.");
            }

            if (lateGatewayTask is not null)
            {
                LateRecoveryCompletion =
                    RecoverLateInitializeResponseAsync(
                        lateGatewayTask,
                        session.Id,
                        session.ConversationId,
                        options.SecretKey);
            }

            throw new InvalidOperationException(
                "Checkout requires investigation.");
        }
    }

    private async Task RecoverLateInitializeResponseAsync(
        Task<Iyzipay.Model.CheckoutFormInitialize> gatewayTask,
        long sessionId,
        string conversationId,
        string secretKey)
    {
        try
        {
            var response = await gatewayTask;

            if (!IyzicoInitializeResponseValidator.Verify(
                    response,
                    conversationId,
                    secretKey))
            {
                return;
            }

            await using var recoveryScope =
                _scopeFactory.CreateAsyncScope();

            var recoveryLifecycle =
                recoveryScope.ServiceProvider
                    .GetRequiredService<
                        PaymentCheckoutLifecycleService>();

            using var recoveryTimeout =
                new CancellationTokenSource(
                    TimeSpan.FromSeconds(10));

            var tokenStored =
                await recoveryLifecycle
                    .StoreVerifiedReviewTokenAsync(
                        sessionId,
                        conversationId,
                        response.Token!,
                        recoveryTimeout.Token);

            if (!tokenStored)
            {
                Microsoft.Extensions.Logging.LoggerExtensions.LogWarning(
                    recoveryScope.ServiceProvider
                        .GetRequiredService<
                            Microsoft.Extensions.Logging.ILogger<
                                IyzicoCheckoutStartService>>(),
                    "Late checkout token recovery rejected. SessionId: {SessionId}",
                    sessionId);
            }
        }
        catch (Exception)
        {
            // Never expose provider tokens or credentials.
            // Keep the checkout blocked for investigation.
            try
            {
                await using var loggingScope =
                    _scopeFactory.CreateAsyncScope();

                Microsoft.Extensions.Logging.LoggerExtensions.LogWarning(
                    loggingScope.ServiceProvider
                        .GetRequiredService<
                            Microsoft.Extensions.Logging.ILogger<
                                IyzicoCheckoutStartService>>(),
                    "Late checkout recovery failed. SessionId: {SessionId}",
                    sessionId);
            }
            catch
            {
                // Recovery must not produce an unobserved exception.
            }
        }
    }

}
