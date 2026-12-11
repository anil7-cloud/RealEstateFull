using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;
using REAL_ESTATE_CLEAN.Infrastructure.Auth;

namespace REAL_ESTATE_CLEAN.Presentation.Api.Controllers;

[ApiController]
[Route("api/email-verification")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class EmailVerificationController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly EmailVerificationService _verification;
    private readonly VerificationEmailSender _sender;

    public EmailVerificationController(
        AppDbContext db,
        EmailVerificationService verification,
        VerificationEmailSender sender)
    {
        _db = db;
        _verification = verification;
        _sender = sender;
    }

    private int GetUserId() =>
        int.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            out var id) && id > 0 ? id : 0;

    [HttpGet("status")]
    public async Task<IActionResult> Status(CancellationToken ct)
    {
        var id = GetUserId();

        if (id <= 0)
            return Unauthorized();

        var user = await _db.Users.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id, ct);

        if (user is null)
            return Unauthorized();

        return Ok(new
        {
            email = user.Email,
            verified =
                user.VerifiedEmail == user.Email &&
                user.EmailVerifiedAtUtc.HasValue &&
                user.EmailVerifiedAtUtc.Value <= DateTime.UtcNow,
            sendingAvailable = _sender.IsReady
        });
    }

    [HttpPost("request")]
    [RequestSizeLimit(1024)]
    public async Task<IActionResult> RequestCode(CancellationToken ct)
    {
        var id = GetUserId();

        if (id <= 0)
            return Unauthorized();

        if (!_sender.IsReady)
            return StatusCode(503);

        var challenge = await _verification.IssueAsync(id, ct);

        if (challenge is null)
            return Conflict();

        var sent = await _sender.SendAsync(
            challenge.Value.Email,
            challenge.Value.Token,
            ct);

        return sent ? Ok() : StatusCode(503);
    }

    public sealed record ConfirmRequest(string? Token);

    [HttpPost("confirm")]
    [RequestSizeLimit(1024)]
    public async Task<IActionResult> Confirm(
        [FromBody] ConfirmRequest request,
        CancellationToken ct)
    {
        var id = GetUserId();

        if (id <= 0)
            return Unauthorized();

        if (request.Token is null ||
            request.Token.Length != 64 ||
            !request.Token.All(Uri.IsHexDigit))
            return BadRequest();

        return await _verification.ConfirmAsync(
            id, request.Token, ct)
            ? Ok(new { verified = true })
            : BadRequest();
    }
}
