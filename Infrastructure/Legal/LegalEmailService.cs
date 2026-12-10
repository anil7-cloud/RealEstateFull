using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;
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

    public Task<bool> SendAsync(
        long orderId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(false);
    }

    private async Task<bool> SendVerifiedAsync(
        long orderId,
        CancellationToken cancellationToken = default)
    {
        var options = _configuration
            .GetSection("LegalEmail")
            .Get<LegalEmailOptions>()
            ?? new LegalEmailOptions();

        if (!options.IsReady ||
            orderId <= 0 ||
            _configuration["Iyzico:Mode"] != "Production" ||
            !_configuration.GetValue<bool>("Iyzico:Enabled"))
            return false;

        var order = await _db.PaymentOrders
            .AsNoTracking()
            .SingleOrDefaultAsync(x =>
                x.Id == orderId &&
                x.Status == "Fulfilled" &&
                x.Provider == "Iyzico" &&
                x.SubscriptionId != null &&
                x.FulfilledAt != null &&
                x.PaidAt != null,
                cancellationToken);

        if (order is null ||
            string.IsNullOrWhiteSpace(order.ProviderTransactionId))
            return false;

        var user = await _db.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == order.UserId,
                cancellationToken);

        if (user is null ||
            !MailAddress.TryCreate(user.Email, out var recipient) ||
            !MailAddress.TryCreate(options.FromAddress, out var sender))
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
            !documents.Select(x => x.DocumentType)
                .ToHashSet(StringComparer.Ordinal)
                .SetEquals(required))
            return false;

        if (documents.Any(x =>
            !LegalDocumentIntegrity.Verify(
                x.DocumentContent,
                x.DocumentHash)))
            return false;

        using var message = new MailMessage();

        message.From = new MailAddress(
            sender.Address,
            options.FromName,
            Encoding.UTF8);

        message.To.Add(recipient);

        message.Subject = "Estarelq - Sözleşme Belgeleriniz";
        message.SubjectEncoding = Encoding.UTF8;
        message.BodyEncoding = Encoding.UTF8;
        message.IsBodyHtml = false;

        message.Body =
            "Merhaba,\n\n" +
            "Abonelik işleminize ait onayladığınız " +
            "sözleşmeler ekte sunulmuştur.\n\n" +
            $"Sipariş numarası: {order.OrderNumber}\n\n" +
            "Belgelerinizi hesabınızın Sözleşmelerim " +
            "bölümünden de indirebilirsiniz.\n\n" +
            "Estarelq";

        foreach (var document in documents)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var bytes = _pdf.Create(document, order);

            var attachment = new Attachment(
                new MemoryStream(bytes),
                $"estarelq-{document.DocumentType}.pdf",
                MediaTypeNames.Application.Pdf);

            message.Attachments.Add(attachment);
        }

        using var smtp = new SmtpClient(
            options.Host,
            options.Port)
        {
            EnableSsl = true,
            UseDefaultCredentials = false,
            Credentials = new NetworkCredential(
                options.Username,
                options.Password),
            DeliveryMethod = SmtpDeliveryMethod.Network
        };

        using var timeout =
            CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken);

        timeout.CancelAfter(TimeSpan.FromSeconds(30));

        await smtp.SendMailAsync(message, timeout.Token);

        return true;
    }
}
