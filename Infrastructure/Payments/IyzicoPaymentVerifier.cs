using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using REAL_ESTATE_CLEAN.Core.Persistence;
using REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

public sealed class IyzicoPaymentVerifier : IPaymentVerifier
{
    private readonly AppDbContext _db;
    private readonly IIyzicoCheckoutGateway _checkout;
    private readonly IIyzicoReportingGateway _reporting;
    private readonly IConfiguration _configuration;
    private readonly Microsoft.Extensions.Hosting.IHostEnvironment _environment;

    public IyzicoPaymentVerifier(
        AppDbContext db,
        IIyzicoCheckoutGateway checkout,
        IIyzicoReportingGateway reporting,
        IConfiguration configuration,
        Microsoft.Extensions.Hosting.IHostEnvironment environment)
    {
        _db = db;
        _checkout = checkout;
        _reporting = reporting;
        _configuration = configuration;
        _environment = environment;
    }

    public async Task<PaymentVerificationResult?> VerifyAsync(
        string orderNumber,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await VerifyCoreAsync(
                orderNumber,
                cancellationToken);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (TimeoutException)
        {
            return null;
        }
        catch (System.Net.Http.HttpRequestException)
        {
            return null;
        }
        catch (OperationCanceledException)
        {
            return null;
        }
    }

    private async Task<PaymentVerificationResult?> VerifyCoreAsync(
        string orderNumber,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(orderNumber) ||
            orderNumber.Length > 64)
            return null;

        if (!_configuration.GetValue<bool>("Iyzico:Enabled"))
            return null;

        var mode = _configuration["Iyzico:Mode"] ?? "Sandbox";

        if (mode != "Sandbox" ||
            _environment.EnvironmentName != "Development")
            return null;

        if (_configuration["Iyzico:BaseUrl"] !=
            "https://sandbox-api.iyzipay.com")
            return null;

        var apiKey = _configuration["Iyzico:ApiKey"];
        var secretKey = _configuration["Iyzico:SecretKey"];

        if (string.IsNullOrWhiteSpace(apiKey) ||
            string.IsNullOrWhiteSpace(secretKey))
            return null;

        var order = await _db.PaymentOrders
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.OrderNumber == orderNumber,
                cancellationToken);

        if (order is null)
            return null;

        var session = await _db
            .Set<PaymentCheckoutSession>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.PaymentOrderId == order.Id,
                cancellationToken);

        if (!IyzicoVerificationContextValidator.Verify(
                order, session, DateTime.UtcNow))
            return null;

        if (order.PaymentEnvironment != "Sandbox" ||
            session is null ||
            session.PaymentEnvironment != "Sandbox")
            return null;

        var request = IyzicoRetrieveRequestFactory.Create(
            order, session, DateTime.UtcNow);

        var checkout = await _checkout
            .RetrieveAsync(request)
            .WaitAsync(
                TimeSpan.FromSeconds(30),
                cancellationToken);

        if (!IyzicoPaymentApprovalValidator.Verify(
                checkout, order, session, secretKey))
            return null;

        var reportRequest =
            IyzicoReportingRequestFactory.CreateDetail(
                checkout, order, session, secretKey);

        cancellationToken.ThrowIfCancellationRequested();

        var report = await Task.Run(
            () => _reporting.RetrieveDetail(reportRequest),
            cancellationToken)
            .WaitAsync(
                TimeSpan.FromSeconds(30),
                cancellationToken);

        if (!IyzicoReportingVerificationValidator.Verify(
                reportRequest,
                report,
                checkout,
                order,
                session,
                secretKey,
                sandboxCompatibility:
                    (_configuration["Iyzico:Mode"] ?? "Sandbox") == "Sandbox" &&
                    _configuration["Iyzico:BaseUrl"] ==
                        "https://sandbox-api.iyzipay.com" &&
                    _configuration.GetValue<bool>("Iyzico:Enabled")))
            return null;

        cancellationToken.ThrowIfCancellationRequested();

        var verifiedAtUtc = DateTime.UtcNow;

        if (!IyzicoVerificationContextValidator.Verify(
                order, session, verifiedAtUtc))
            return null;

        if (!IyzicoStoredUtcValidator.TryNormalize(
                order.CreatedAt, out var orderCreatedUtc) ||
            !IyzicoStoredUtcValidator.TryNormalize(
                order.ExpiresAt, out var orderExpiresUtc) ||
            !IyzicoStoredUtcValidator.TryNormalize(
                session!.CreatedAt, out var sessionCreatedUtc) ||
            !IyzicoStoredUtcValidator.TryNormalize(
                session.ExpiresAt, out var sessionExpiresUtc))
            return null;

        if (!PaymentObservationValidator.Verify(
                orderCreatedUtc,
                orderExpiresUtc,
                sessionCreatedUtc,
                sessionExpiresUtc,
                verifiedAtUtc,
                DateTime.UtcNow))
            return null;

        if (!_configuration.GetValue<bool>("Iyzico:Enabled") ||
            (_configuration["Iyzico:Mode"] ?? "Sandbox") != "Sandbox" ||
            _configuration["Iyzico:BaseUrl"] !=
                "https://sandbox-api.iyzipay.com" ||
            _configuration["Iyzico:ApiKey"] != apiKey ||
            _configuration["Iyzico:SecretKey"] != secretKey)
            return null;

        cancellationToken.ThrowIfCancellationRequested();

        return new PaymentVerificationResult(
            IsVerified: true,
            Provider: "Iyzico",
            OrderNumber: order.OrderNumber,
            ProviderTransactionId: checkout!.PaymentId,
            AmountMinor: order.AmountMinor,
            Currency: order.Currency,
            PaidAtUtc: null,
            VerifiedAtUtc: verifiedAtUtc);
    }
}
