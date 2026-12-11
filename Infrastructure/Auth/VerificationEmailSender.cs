using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;

namespace REAL_ESTATE_CLEAN.Infrastructure.Auth;

public sealed class VerificationEmailSender
{
    private readonly IConfiguration _config;

    public VerificationEmailSender(IConfiguration config)
    {
        _config = config;
    }

    public bool IsReady =>
        _config.GetValue<bool>("VerificationEmail:Enabled") &&
        !string.IsNullOrWhiteSpace(_config["VerificationEmail:Host"]) &&
        !string.IsNullOrWhiteSpace(_config["VerificationEmail:Username"]) &&
        !string.IsNullOrWhiteSpace(_config["VerificationEmail:Password"]) &&
        MailAddress.TryCreate(
            _config["VerificationEmail:FromAddress"],
            out _) &&
        _config.GetValue<int>("VerificationEmail:Port", 587) == 587;

    internal async Task<bool> SendAsync(
        string email,
        string token,
        CancellationToken ct = default)
    {
        if (!IsReady ||
            string.IsNullOrWhiteSpace(token) ||
            token.Length != 64 ||
            !token.All(Uri.IsHexDigit) ||
            !MailAddress.TryCreate(email, out var recipient) ||
            recipient.Address != email)
            return false;

        using var timeout =
            CancellationTokenSource.CreateLinkedTokenSource(ct);

        timeout.CancelAfter(TimeSpan.FromSeconds(30));

        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(
                    _config["VerificationEmail:FromAddress"]!,
                    "Estarelq"),
                Subject = "Estarelq e-posta doğrulama",
                Body =
                    "E-posta doğrulama kodunuz:\n\n" +
                    token +
                    "\n\nKod 15 dakika geçerlidir." +
                    "\nBu işlemi siz başlatmadıysanız mesajı yok sayın.",
                IsBodyHtml = false
            };

            message.To.Add(recipient);

            using var smtp = new SmtpClient(
                _config["VerificationEmail:Host"]!, 587)
            {
                EnableSsl = true,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(
                    _config["VerificationEmail:Username"],
                    _config["VerificationEmail:Password"])
            };

            await smtp.SendMailAsync(message, timeout.Token);

            return true;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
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
