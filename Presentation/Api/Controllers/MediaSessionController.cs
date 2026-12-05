using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace REAL_ESTATE_CLEAN.Presentation.Api.Controllers;

[ApiController]
[Route("api/media-session")]
public class MediaSessionController : ControllerBase
{
    private const string MediaScheme = "EstarelqMedia";

    [Authorize(
        AuthenticationSchemes =
            JwtBearerDefaults.AuthenticationScheme)]
    [HttpPost("start")]
    public async Task<IActionResult> Start()
    {

        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (!int.TryParse(userId, out var id) || id <= 0)
            return Unauthorized();

        var jwt = await HttpContext.AuthenticateAsync(
            JwtBearerDefaults.AuthenticationScheme);


        var now = DateTimeOffset.UtcNow;

        if (!jwt.Succeeded ||
            jwt.Properties?.ExpiresUtc is not { } jwtExpiry ||
            jwtExpiry <= now)
        {
            return Unauthorized();
        }

        var expires = now.AddMinutes(30);

        if (jwtExpiry < expires)
            expires = jwtExpiry;

        var identity = new ClaimsIdentity(
            new[]
            {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    id.ToString())
            },
            MediaScheme);

        Response.Headers["Cache-Control"] = "no-store";

        if (Request.Cookies.ContainsKey("Estarelq.Media"))
        {
            return Conflict(new
            {
                message = "Previous media session must be ended first."
            });
        }


        await HttpContext.SignInAsync(
            MediaScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties
            {
                IsPersistent = false,
                AllowRefresh = false,
                IssuedUtc = now,
                ExpiresUtc = expires
            });

        Response.Headers["Cache-Control"] = "no-store";


        return Ok(new
        {
            message = "Medya oturumu oluşturuldu.",
            expiresAt = expires
        });
    }

    [AllowAnonymous]
    [HttpPost("end")]
    public async Task<IActionResult> End()
    {
        if (!Request.Headers.TryGetValue(
                "X-Estarelq-Media-Session", out var sessionHeader) ||
            sessionHeader.Count != 1 ||
            sessionHeader.ToString() != "end")
        {
            return BadRequest();
        }

        if (Request.Headers.TryGetValue(
                "Sec-Fetch-Site", out var fetchSite) &&
            fetchSite.ToString() != "same-origin")
        {
            return StatusCode(403);
        }


        await HttpContext.SignOutAsync(MediaScheme);

        Response.Headers["Cache-Control"] = "no-store";

        return NoContent();
    }
}
