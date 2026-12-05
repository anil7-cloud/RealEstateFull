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
