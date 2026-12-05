using Microsoft.AspNetCore.Mvc;
using REAL_ESTATE_CLEAN.Core.Application.Services;

namespace REAL_ESTATE_CLEAN.Presentation.Api.Controllers;

[Microsoft.AspNetCore.Authorization.Authorize(
    AuthenticationSchemes = "Bearer")]
[Microsoft.AspNetCore.Mvc.TypeFilter(
    typeof(REAL_ESTATE_CLEAN.Infrastructure.Auth.MatchAccessExceptionFilter))]
[ApiController]
[Route("api/lead-dashboard")]
public class LeadDashboardController : ControllerBase
{
    private readonly LeadDashboardService _service;

    public LeadDashboardController(
        LeadDashboardService service)
    {
        _service = service;
    }


    [HttpGet("summary")]
    public async Task<IActionResult> Summary()
    {
        return Ok(await _service.GetSummaryAsync());
    }


    [HttpGet("statistics")]
    public async Task<IActionResult> Statistics()
    {
        return Ok(await _service.GetStatisticsAsync());
    }


    [HttpGet("pipeline")]
    public async Task<IActionResult> Pipeline()
    {
        return Ok(await _service.GetPipelineAsync());
    }


    [HttpGet("performance")]
    public async Task<IActionResult> Performance()
    {
        return Ok(await _service.GetPerformanceAsync());
    }
}
