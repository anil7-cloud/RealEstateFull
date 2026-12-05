using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using REAL_ESTATE_CLEAN.Core.Persistence;
using REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

namespace REAL_ESTATE_CLEAN.Controllers;

[ApiController]
[Authorize(AuthenticationSchemes = "Bearer")]
[Route("api/ai/customer-ranking")]
public class AiCustomerRankingController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly FeatureAccessService _features;

    public AiCustomerRankingController(
        AppDbContext context,
        FeatureAccessService features)
    {
        _context = context;
        _features = features;
    }

    [HttpGet]
    public async Task<IActionResult> GetCustomerRanking()
    {
        if (!int.TryParse(
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            out var userId) || userId <= 0)
        {
            return Unauthorized();
        }

        if (!await _features.CanAccessAsync(
            userId, PackageFeature.AiMatching))
        {
            return Forbid();
        }

        var matches = await (
            from m in _context.Set<PropertyCustomerMatch>()
                .AsNoTracking()
            join p in _context.Properties
                on m.PropertyId equals p.Id
            join l in _context.Leads
                on m.LeadId equals l.Id
            where p.AppUserId == userId
                && l.AppUserId == userId
                && p.IsActive
            select new
            {
                Property = new
                {
                    p.Id,
                    p.Title
                },
                LeadId = l.Id,
                Name = l.Name,
                Score = m.MatchScore
            }
        ).ToListAsync();

        return Ok(matches
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.Property.Id)
            .ThenBy(x => x.LeadId));
    }
}
