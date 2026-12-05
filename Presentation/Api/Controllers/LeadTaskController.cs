using Microsoft.AspNetCore.Mvc;
using REAL_ESTATE_CLEAN.Core.Application.Services;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Presentation.Api.Controllers;

[Microsoft.AspNetCore.Authorization.Authorize(
    AuthenticationSchemes = "Bearer")]
[Microsoft.AspNetCore.Mvc.TypeFilter(
    typeof(REAL_ESTATE_CLEAN.Infrastructure.Auth.MatchAccessExceptionFilter))]
[ApiController]
[Route("api/lead-task")]
public class LeadTaskController : ControllerBase
{
    private readonly LeadTaskService _service;


    public LeadTaskController(LeadTaskService service)
    {
        _service = service;
    }


    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await _service.GetAllAsync());
    }


    [HttpGet("lead/{leadId}")]
    public async Task<IActionResult> GetByLead(int leadId)
    {
        return Ok(await _service.GetByLeadAsync(leadId));
    }


    [HttpPost]
    public async Task<IActionResult> Create(LeadTask task)
    {
        return Ok(await _service.CreateAsync(task));
    }


    [HttpPut("{id}/complete")]
    public async Task<IActionResult> Complete(
        int id,
        string note)
    {
        var result = await _service.CompleteAsync(id, note);

        if (!result)
            return NotFound();

        return Ok();
    }


    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _service.DeleteAsync(id);

        if (!result)
            return NotFound();

        return Ok();
    }
}
