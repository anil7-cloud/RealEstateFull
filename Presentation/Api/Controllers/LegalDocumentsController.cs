using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;
using REAL_ESTATE_CLEAN.Infrastructure.Legal;

namespace REAL_ESTATE_CLEAN.Presentation.Api.Controllers;

[ApiController]
[Route("api/legal-documents")]
[Authorize(AuthenticationSchemes =
    JwtBearerDefaults.AuthenticationScheme)]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class LegalDocumentsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly LegalPdfService _pdf;

    public LegalDocumentsController(
        AppDbContext db,
        LegalPdfService pdf)
    {
        _db = db;
        _pdf = pdf;
    }

    private int? GetUserId()
    {
        var value = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        return int.TryParse(value, out var id) && id > 0
            ? id
            : null;
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();

        if (userId is null)
            return Unauthorized();

        if (page < 1 || page > 100000 ||
            pageSize < 1 || pageSize > 100)
            return BadRequest();

        var query =
            from acceptance in _db.LegalAcceptances.AsNoTracking()
            join order in _db.PaymentOrders.AsNoTracking()
                on acceptance.PaymentOrderId equals order.Id
            where acceptance.UserId == userId.Value
                && order.UserId == userId.Value
            select new
            {
                acceptance.Id,
                order.OrderNumber,
                acceptance.DocumentType,
                acceptance.DocumentVersion,
                acceptance.DocumentHash,
                acceptance.AcceptedAtUtc
            };

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(x => x.AcceptedAtUtc)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            page,
            pageSize,
            total,
            items
        });
    }

    [HttpGet("{id:long}/pdf")]
    public async Task<IActionResult> Download(
        long id,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();

        if (userId is null)
            return Unauthorized();

        if (id <= 0)
            return NotFound();

        var acceptance = await _db.LegalAcceptances
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == id &&
                     x.UserId == userId.Value,
                cancellationToken);

        if (acceptance is null)
            return NotFound();

        var order = await _db.PaymentOrders
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == acceptance.PaymentOrderId &&
                     x.UserId == userId.Value,
                cancellationToken);

        if (order is null)
            return NotFound();

        if (!LegalDocumentIntegrity.Verify(
            acceptance.DocumentContent,
            acceptance.DocumentHash))
        {
            return Conflict(new
            {
                message = "Document integrity verification failed."
            });
        }

        cancellationToken.ThrowIfCancellationRequested();

        var bytes = _pdf.Create(acceptance, order);

        Response.Headers["X-Content-Type-Options"] =
            "nosniff";

        return File(
            bytes,
            "application/pdf",
            $"estarelq-contract-{acceptance.Id}.pdf");
    }
}
