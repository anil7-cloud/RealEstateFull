using Microsoft.AspNetCore.Mvc;
using REAL_ESTATE_CLEAN.Core.Application.Services;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Presentation.Api.Controllers;

[Microsoft.AspNetCore.Authorization.Authorize(AuthenticationSchemes = "Bearer")]
[ApiController]
[Route("api/[controller]")]
public class LeadController : ControllerBase
{
    private readonly LeadService _leadService;

    public LeadController(LeadService leadService)
    {
        _leadService = leadService;
    }


    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        if (!int.TryParse(
            User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier
            )?.Value, out var userId) || userId <= 0)
            return Unauthorized();


        var leads = await _leadService.GetAllAsync(userId);

        return Ok(leads);
    }


    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        if (!int.TryParse(
            User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier
            )?.Value, out var userId) || userId <= 0)
            return Unauthorized();


        var lead = await _leadService.GetByIdAsync(id, userId);

        if (lead == null)
            return NotFound();

        return Ok(lead);
    }


    [HttpPost]
    public async Task<IActionResult> Create([FromBody] Lead request)
    {
        if (!int.TryParse(
            User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier
            )?.Value, out var userId) || userId <= 0)
            return Unauthorized();


        try
        {
            var result = await _leadService.CreateAsync(request, userId);
            return Ok(result);
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized();
        }
        catch (InvalidOperationException ex)
            when (ex.Message == "CUSTOMER_QUOTA_EXCEEDED")
        {
            return Conflict(new
            {
                message = "Musteri limitine ulastiniz."
            });
        }
    }


    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (!int.TryParse(
            User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier
            )?.Value, out var userId) || userId <= 0)
            return Unauthorized();


        var result = await _leadService.DeleteAsync(id, userId);

        if (!result)
            return NotFound();

        return Ok(new
        {
            message = "Lead deleted"
        });
    }
}
