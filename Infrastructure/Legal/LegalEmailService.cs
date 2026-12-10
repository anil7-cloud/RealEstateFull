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

}
