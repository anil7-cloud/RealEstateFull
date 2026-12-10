using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using REAL_ESTATE_CLEAN.Core.Persistence;
using REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

namespace REAL_ESTATE_CLEAN.Presentation.Api.Controllers;

[ApiController]
[Route("api/payment-orders")]
[Authorize(AuthenticationSchemes =
    JwtBearerDefaults.AuthenticationScheme)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PaymentOrdersController : ControllerBase
{
    private readonly PaymentOrderService _orders;

    public PaymentOrdersController(
        PaymentOrderService orders)
    {
        _orders = orders;
    }

    private int? GetUserId()
    {
        var value = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        return int.TryParse(value, out var id) && id > 0
            ? id
            : null;
    }

    [HttpPost("subscription")]
    public async Task<IActionResult> CreateSubscriptionOrder(
        [FromBody] CreateSubscriptionOrderRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();

        if (userId is null)
            return Unauthorized();

        try
        {
            var order = await _orders
                .CreateSubscriptionOrderAsync(
                    userId.Value,
                    request.PlanCode,
                    cancellationToken);

            return CreatedAtAction(
                nameof(GetOrder),
                new { orderNumber = order.OrderNumber },
                ToResponse(order));
        }
        catch (ArgumentException)
        {
            return BadRequest(new
            {
                message = "Gecersiz ucretli uyelik paketi."
            });
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized();
        }
    }


    [HttpGet("{orderNumber}/legal-documents")]
    public async Task<IActionResult> GetLegalDocuments(
        string orderNumber,
        [FromServices]
        REAL_ESTATE_CLEAN.Infrastructure.Legal.LegalDocumentCatalog catalog,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();

        if (userId is null)
            return Unauthorized();

        var order = await _orders.GetUserOrderAsync(
            userId.Value, orderNumber, cancellationToken);

        if (order is null)
            return NotFound();

        if (order.Status != "Pending" ||
            order.ExpiresAt <= DateTime.UtcNow)
            return Conflict();

        var documents = new[]
        {
            "Terms", "DistanceSales", "PreInformation"
        }.Select(type =>
            REAL_ESTATE_CLEAN.Infrastructure.Legal
                .OrderLegalDocument.Create(
                    catalog.GetDocument(type), order))
         .ToArray();

        if (documents.Any(x => x is null))
            return StatusCode(503);

        return Ok(documents);
    }

    [HttpPost("{orderNumber}/legal-acceptance")]
    [RequestSizeLimit(4096)]
    public async Task<IActionResult> AcceptLegalDocument(
        string orderNumber,
        [FromBody] REAL_ESTATE_CLEAN.Infrastructure.Legal.LegalApproval[] request,
        [FromServices]
        REAL_ESTATE_CLEAN.Infrastructure.Legal.LegalAcceptanceService acceptance,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();

        if (userId is null)
            return Unauthorized();

        var order = await _orders.GetUserOrderAsync(
            userId.Value, orderNumber, cancellationToken);

        if (order is null)
            return NotFound();

        var accepted = await acceptance.AcceptAllAsync(
            userId.Value,
            order.Id,
            request,
            cancellationToken);

        return accepted ? Ok() : Conflict();
    }

    [HttpPost("{orderNumber}/browser-ticket")]
    public async Task<IActionResult> IssueBrowserTicket(
        string orderNumber,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();

        if (userId is null)
            return Unauthorized();

        var environment = HttpContext.RequestServices
            .GetRequiredService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>();

        var configuration = HttpContext.RequestServices
            .GetRequiredService<IConfiguration>();

        if (environment.EnvironmentName != "Development" ||
            !configuration.GetValue<bool>("Iyzico:Enabled"))
            return StatusCode(503);

        if (string.IsNullOrWhiteSpace(orderNumber) ||
            orderNumber.Length > 64)
            return BadRequest();

        var order = await _orders.GetUserOrderAsync(
            userId.Value,
            orderNumber,
            cancellationToken);

        if (order is null)
            return NotFound();

        if (order.UserId != userId.Value ||
            order.Status != "Pending" ||
            order.OrderType != "Subscription" ||
            order.Currency != "TRY" ||
            order.Quantity != 1 ||
            order.AmountMinor <= 0 ||
            order.ExpiresAt <= DateTime.UtcNow)
            return Conflict();

        if (configuration.GetValue<bool>(
                "Legal:RequireCheckoutAcceptance") ||
            configuration["Iyzico:Mode"] == "Production")
        {
            var legalGuard = HttpContext.RequestServices
                .GetRequiredService<
                    REAL_ESTATE_CLEAN.Infrastructure.Legal.LegalCheckoutGuard>();

            if (!await legalGuard.VerifyAsync(
                    userId.Value,
                    order.Id,
                    cancellationToken))
                return Conflict(new
                {
                    message = "Zorunlu sozlesme onaylari eksik."
                });
        }

        var tickets = HttpContext.RequestServices
            .GetRequiredService<
                REAL_ESTATE_CLEAN.Infrastructure.Payments.PaymentBrowserTicketStore>();

        try
        {
            var ticket = tickets.Issue(
                userId.Value,
                order.OrderNumber);

            return Ok(new { ticket });
        }
        catch (InvalidOperationException)
        {
            return StatusCode(503);
        }
    }

    [AllowAnonymous]
    [HttpPost("browser-checkout")]
    [Consumes("application/json")]
    [RequestSizeLimit(16384)]
    public async Task<IActionResult> StartBrowserCheckout(
        [FromBody] BrowserCheckoutRequest request,
        [FromServices]
        REAL_ESTATE_CLEAN.Infrastructure.Payments.IyzicoCheckoutStartService checkout,
        CancellationToken cancellationToken)
    {
        var environment = HttpContext.RequestServices
            .GetRequiredService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>();

        var configuration = HttpContext.RequestServices
            .GetRequiredService<IConfiguration>();

        if (environment.EnvironmentName != "Development" ||
            !configuration.GetValue<bool>("Iyzico:Enabled"))
            return StatusCode(503);

        var origin = Request.Headers["Origin"];

        if (origin.Count != 1 ||
            origin.ToString() != "http://127.0.0.1:5198")
            return StatusCode(403);

        if (request.Billing is null)
            return BadRequest();

        var buyerIp = HttpContext.Connection.RemoteIpAddress;

        if (buyerIp is null)
            return BadRequest();

        if (buyerIp.IsIPv4MappedToIPv6)
            buyerIp = buyerIp.MapToIPv4();

        if (buyerIp.Equals(System.Net.IPAddress.Any) ||
            buyerIp.Equals(System.Net.IPAddress.IPv6Any) ||
            buyerIp.Equals(System.Net.IPAddress.None))
            return BadRequest();

        if (environment.EnvironmentName != "Development" &&
            !REAL_ESTATE_CLEAN.Infrastructure.Payments
                .PaymentClientIpValidator.IsPublicAddress(buyerIp))
            return StatusCode(503);

        var tickets = HttpContext.RequestServices
            .GetRequiredService<
                REAL_ESTATE_CLEAN.Infrastructure.Payments.PaymentBrowserTicketStore>();

        if (!tickets.TryConsume(
                request.Ticket,
                out var userId,
                out var orderNumber))
            return Unauthorized();

        try
        {
            if (configuration.GetValue<bool>(
                    "Legal:RequireCheckoutAcceptance") ||
                configuration["Iyzico:Mode"] == "Production")
            {
                var order = await _orders.GetUserOrderAsync(
                    userId, orderNumber, cancellationToken);

                if (order is null)
                    return NotFound();

                var legalGuard = HttpContext.RequestServices
                    .GetRequiredService<
                        REAL_ESTATE_CLEAN.Infrastructure.Legal.LegalCheckoutGuard>();

                if (!await legalGuard.VerifyAsync(
                        userId,
                        order.Id,
                        cancellationToken))
                    return Conflict();
            }

            var paymentPageUrl = await checkout.StartAsync(
                userId,
                orderNumber,
                request.Billing,
                buyerIp,
                cancellationToken);

            return Ok(new { paymentPageUrl });
        }
        catch (UnauthorizedAccessException)
        {
            return NotFound();
        }
        catch (ArgumentException)
        {
            return BadRequest();
        }
        catch (InvalidOperationException)
        {
            return Conflict();
        }
    }

    [HttpPost("{orderNumber}/checkout")]
    public IActionResult LegacyCheckoutDisabled()
    {
        return StatusCode(410);
    }

    [HttpGet("{orderNumber}")]
    public async Task<IActionResult> GetOrder(
        string orderNumber,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();

        if (userId is null)
            return Unauthorized();

        var order = await _orders.GetUserOrderAsync(
            userId.Value,
            orderNumber,
            cancellationToken);

        if (order is null)
            return NotFound();

        return Ok(ToResponse(order));
    }

    [HttpGet]
    public async Task<IActionResult> GetOrders(
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();

        if (userId is null)
            return Unauthorized();

        var orders = await _orders.GetUserOrdersAsync(
            userId.Value,
            cancellationToken);

        return Ok(orders.Select(ToResponse));
    }

    private static object ToResponse(PaymentOrder order)
    {
        return new
        {
            order.OrderNumber,
            order.OrderType,
            order.PlanCode,
            order.AmountMinor,
            Amount = order.AmountMinor / 100m,
            order.Currency,
            order.Status,
            order.Quantity,
            order.CreatedAt,
            order.ExpiresAt,
            order.PaidAt,
            order.FulfilledAt
        };
    }
}

public sealed class CreateSubscriptionOrderRequest
{
    public string PlanCode { get; set; } = string.Empty;
}


public sealed class BrowserCheckoutRequest
{
    public string? Ticket { get; set; }

    public PaymentBillingDetails? Billing { get; set; }
}
