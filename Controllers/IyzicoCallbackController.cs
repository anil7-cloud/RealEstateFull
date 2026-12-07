using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;
using REAL_ESTATE_CLEAN.Core.Application.Subscriptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace REAL_ESTATE_CLEAN.Controllers;

[ApiController]
[Route("api/payments/iyzico/callback")]
[AllowAnonymous]
[EnableRateLimiting("IyzicoCallbackRateLimit")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class IyzicoCallbackController : ControllerBase
{
    [HttpPost]
    [Consumes("application/x-www-form-urlencoded")]
    [RequestSizeLimit(4096)]
    [RequestFormLimits(
        ValueCountLimit = 8,
        KeyLengthLimit = 64,
        ValueLengthLimit = 512)]
    public async Task<IActionResult> Receive(
        [FromServices] AppDbContext db,
        [FromServices] PaymentFulfillmentService fulfillment,
        [FromServices] IConfiguration configuration,
        CancellationToken cancellationToken)
    {
        if (!Request.HasFormContentType)
            return StatusCode(415);

        IFormCollection form;

        try
        {
            form = await Request.ReadFormAsync(
                cancellationToken);
        }
        catch (InvalidDataException)
        {
            return BadRequest();
        }
        catch (BadHttpRequestException ex)
        {
            return StatusCode(ex.StatusCode);
        }

        if (!form.TryGetValue("token", out var values) ||
            values.Count != 1)
        {
            return BadRequest();
        }

        var token = values[0];

        if (string.IsNullOrWhiteSpace(token) ||
            token.Length > 512 ||
            token.Any(c =>
                char.IsControl(c) ||
                char.IsWhiteSpace(c) ||
                c == ':'))
        {
            return BadRequest();
        }

        if (!configuration.GetValue<bool>("Iyzico:Enabled"))
            return StatusCode(503);

        var order = await (
            from session in db.PaymentCheckoutSessions.AsNoTracking()
            join payment in db.PaymentOrders.AsNoTracking()
                on session.PaymentOrderId equals payment.Id
            where session.Provider == "Iyzico"
                && session.Token == token
                && session.UserId == payment.UserId
            select new
            {
                payment.OrderNumber,
                payment.Status,
                payment.Provider,
                payment.SubscriptionId,
                payment.ProviderTransactionId,
                SessionStatus = session.Status
            }
        ).SingleOrDefaultAsync(cancellationToken);

        if (order is null)
            return NotFound();

        if (order.Status == "Fulfilled")
        {
            if (order.Provider == "Iyzico" &&
                order.SubscriptionId.HasValue &&
                !string.IsNullOrWhiteSpace(order.ProviderTransactionId) &&
                order.SessionStatus == PaymentCheckoutStates.Completed)
            {
                return Ok(new { status = "verified" });
            }

            return StatusCode(503);
        }

        if (order.Status != "Pending" ||
            (order.SessionStatus != PaymentCheckoutStates.Ready &&
             order.SessionStatus != PaymentCheckoutStates.ReviewRequired))
        {
            return StatusCode(409);
        }

        bool fulfilled;

        try
        {
            fulfilled = await fulfillment.FulfillAsync(
                order.OrderNumber,
                cancellationToken);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            fulfilled = false;
        }
        catch (System.Data.Common.DbException)
        {
            db.ChangeTracker.Clear();
            fulfilled = false;
        }

        if (!fulfilled)
        {
            var alreadyCompleted = await (
                from session in db.PaymentCheckoutSessions.AsNoTracking()
                join payment in db.PaymentOrders.AsNoTracking()
                    on session.PaymentOrderId equals payment.Id
                where session.Provider == "Iyzico"
                    && session.Token == token
                    && session.UserId == payment.UserId
                    && payment.OrderNumber == order.OrderNumber
                    && payment.Status == "Fulfilled"
                    && payment.Provider == "Iyzico"
                    && payment.SubscriptionId.HasValue
                    && payment.ProviderTransactionId != null
                    && payment.ProviderTransactionId.Trim() != ""
                    && session.Status == PaymentCheckoutStates.Completed
                select payment.Id
            ).AnyAsync(cancellationToken);

            if (!alreadyCompleted)
                return StatusCode(503);
        }

        return Ok(new { status = "verified" });
    }
}
