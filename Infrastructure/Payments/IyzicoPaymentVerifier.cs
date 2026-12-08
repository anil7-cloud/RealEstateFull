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

    public IyzicoPaymentVerifier(
        AppDbContext db,
        IIyzicoCheckoutGateway checkout,
        IIyzicoReportingGateway reporting,
        IConfiguration configuration)
    {
        _db = db;
        _checkout = checkout;
        _reporting = reporting;
        _configuration = configuration;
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

        var secretKey = _configuration["Iyzico:SecretKey"];

        if (string.IsNullOrWhiteSpace(secretKey))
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
                secretKey))
            return null;

        var verifiedAtUtc = DateTime.UtcNow;

        if (!IyzicoVerificationContextValidator.Verify(
                order, session, verifiedAtUtc))
            return null;

        if (report?.Payments is null ||
            report.Payments.Count != 1)
            return null;

        if (!IyzicoStoredUtcValidator.TryNormalize(
                order.CreatedAt, out var createdAtUtc) ||
            !IyzicoStoredUtcValidator.TryNormalize(
                order.ExpiresAt, out var expiresAtUtc))
            return null;

        if (!IyzicoPaymentTimestampValidator.TryValidate(
                report.Payments[0].CreatedDate,
                createdAtUtc,
                expiresAtUtc,
                DateTime.UtcNow,
                out var paidAtUtc))
            return null;

        // Fail closed until authoritative payment time
        // and reporting semantics are confirmed.
        return null;
    }
}
