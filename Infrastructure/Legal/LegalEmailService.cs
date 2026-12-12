using System.Net;
using System.Net.Mail;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Infrastructure.Legal;

public sealed class LegalEmailService
{
    private readonly AppDbContext _db;
    private readonly LegalPdfService _pdf;
    private readonly IConfiguration _configuration;

    public LegalEmailService(
        AppDbContext db,
        LegalPdfService pdf,
        IConfiguration configuration)
    {
        _db = db;
        _pdf = pdf;
        _configuration = configuration;
    }

    internal async Task<bool> SendAsync(
        long orderId,
        string leaseToken,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(leaseToken) ||
            !Guid.TryParseExact(leaseToken, "N", out _))
            return false;

        var options = _configuration
            .GetSection("LegalEmail")
            .Get<LegalEmailOptions>();

        if (options?.IsReady != true ||
            !_configuration.GetValue<bool>("Iyzico:Enabled") ||
            _configuration["Iyzico:Mode"] != "Production")
            return false;

        var order = await _db.PaymentOrders
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == orderId,
                cancellationToken);

        if (order is null ||
            order.Status != "Fulfilled" ||
            order.PaymentEnvironment != "Production" ||
            order.Provider != "Iyzico" ||
            string.IsNullOrWhiteSpace(order.ProviderTransactionId) ||
            !order.SubscriptionId.HasValue ||
            !order.PaidAt.HasValue ||
            !order.FulfilledAt.HasValue ||
            !order.ContractRecipientVerifiedAtUtc.HasValue ||
            order.ContractRecipientVerifiedAtUtc.Value > order.CreatedAt ||
            string.IsNullOrWhiteSpace(order.ContractRecipientEmail) ||
            !MailAddress.TryCreate(
                order.ContractRecipientEmail, out var recipient) ||
            recipient.Address != order.ContractRecipientEmail)
            return false;

        var authorized = await _db.LegalEmailDeliveries
            .AsNoTracking()
            .AnyAsync(x =>
                x.PaymentOrderId == orderId &&
                x.Status == "Sending" &&
                x.LeaseToken == leaseToken &&
                x.LeaseUntilUtc > DateTime.UtcNow,
                cancellationToken);

        if (!authorized)
            return false;

        var completedSession = await _db.PaymentCheckoutSessions
            .AsNoTracking()
            .AnyAsync(x =>
                x.PaymentOrderId == order.Id &&
                x.UserId == order.UserId &&
                x.Provider == "Iyzico" &&
                x.PaymentEnvironment == "Production" &&
                x.Status == "Completed",
                cancellationToken);

        if (!completedSession)
            return false;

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

        if (documents.Count != 3 ||
            required.Any(type =>
                documents.Count(x => x.DocumentType == type) != 1))
            return false;

        if (documents.Any(x =>
            x.AcceptedAtUtc < order.CreatedAt ||
            x.AcceptedAtUtc > order.PaidAt.Value))
            return false;

        using var timeout =
            CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken);

        timeout.CancelAfter(TimeSpan.FromSeconds(30));

        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(
                    options.FromAddress,
                    options.FromName),
                Subject = "Estarelq - Satış sözleşmeleriniz",
                Body = "Satın alma işleminize ait sözleşmeler " +
                       "PDF olarak ekte sunulmuştur.",
                IsBodyHtml = false
            };

            message.To.Add(recipient);

            foreach (var document in documents)
            {
                timeout.Token.ThrowIfCancellationRequested();

                var bytes = _pdf.Create(document, order);

                message.Attachments.Add(
                    new Attachment(
                        new MemoryStream(bytes, writable: false),
                        $"estarelq-contract-{document.Id}.pdf",
                        "application/pdf"));
            }

            using var smtp = new SmtpClient(
                options.Host, options.Port)
            {
                EnableSsl = true,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(
                    options.Username,
                    options.Password)
            };

            var stillAuthorized = await _db.LegalEmailDeliveries
                .AsNoTracking()
                .AnyAsync(x =>
                    x.PaymentOrderId == orderId &&
                    x.Status == "Sending" &&
                    x.LeaseToken == leaseToken &&
                    x.LeaseUntilUtc >
                        DateTime.UtcNow.AddSeconds(30),
                    timeout.Token);

            if (!stillAuthorized)
                return false;

            var currentOptions = _configuration
                .GetSection("LegalEmail")
                .Get<LegalEmailOptions>();

            if (currentOptions?.IsReady != true ||
                !_configuration.GetValue<bool>("Iyzico:Enabled") ||
                _configuration["Iyzico:Mode"] != "Production" ||
                currentOptions.Host != options.Host ||
                currentOptions.Port != options.Port ||
                currentOptions.Username != options.Username ||
                currentOptions.Password != options.Password ||
                currentOptions.FromAddress != options.FromAddress ||
                currentOptions.FromName != options.FromName)
                return false;

            await smtp.SendMailAsync(message, timeout.Token);

            return true;
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (SmtpException)
        {
            return false;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
