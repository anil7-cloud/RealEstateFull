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

        // Verification is intentionally disabled until
        // authoritative provider verification is available.

        return StatusCode(503);
    }
}
