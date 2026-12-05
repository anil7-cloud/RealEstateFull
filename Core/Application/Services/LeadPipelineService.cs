using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Core.Application.Services;

public class LeadPipelineService
{
    private readonly AppDbContext _context;
    private readonly CrmAccessService _access;
    private readonly IHttpContextAccessor _http;

    private async Task<int> RequireUserAsync()
    {
        var principal = _http.HttpContext?.User;

        if (principal?.Identity?.IsAuthenticated != true ||
            !int.TryParse(
                principal.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                out var userId) || userId <= 0)
        {
            throw new UnauthorizedAccessException();
        }

        await _access.RequireAsync(userId);
        return userId;
    }


    public LeadPipelineService(
        AppDbContext context,
        CrmAccessService access,
        IHttpContextAccessor http)
    {
        _context = context;
        _access = access;
        _http = http;
    }


    public async Task<List<LeadPipeline>> GetAllAsync()
    {
        var userId = await RequireUserAsync();
        return await _context.LeadPipelines
            .Where(x =>
                _context.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }


    public async Task<List<LeadPipeline>> GetByLeadAsync(int leadId)
    {
        var userId = await RequireUserAsync();
        return await _context.LeadPipelines
            .Where(x =>
                _context.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .Where(x => x.LeadId == leadId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }


    public async Task<LeadPipeline?> GetByIdAsync(int id)
    {
        var userId = await RequireUserAsync();
        return await _context.LeadPipelines
            .Where(x =>
                _context.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .FirstOrDefaultAsync(x => x.Id == id);
    }


    public async Task<LeadPipeline> CreateAsync(LeadPipeline pipeline)
    {
        var userId = await RequireUserAsync();
        pipeline.CreatedAt = DateTime.UtcNow;

        await _access.RequireOwnershipAsync(
            userId, pipeline.LeadId, pipeline.PropertyId);

        pipeline.Id = 0;
        pipeline.AssignedUserId = userId;

        pipeline.Stage = "New";
        pipeline.Probability = 0;
        pipeline.IsWon = false;
        pipeline.IsLost = false;
        pipeline.FinalAmount = null;
        pipeline.LostReason = null;
        pipeline.UpdatedAt = null;

        _context.LeadPipelines.Add(pipeline);

        await _context.SaveChangesAsync();

        return pipeline;
    }


    public async Task<bool> UpdateStageAsync(
        int id,
        string stage,
        int probability)
    {
        var userId = await RequireUserAsync();
        var pipeline = await _context.LeadPipelines
            .Where(x =>
                _context.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .FirstOrDefaultAsync(x => x.Id == id);

        if (pipeline == null)
            return false;


        var allowedStages = new[]
        {
            "New", "Contacted", "Meeting",
            "Offer", "Negotiation", "Won", "Lost"
        };

        if (!allowedStages.Contains(stage) ||
            probability < 0 || probability > 100)
            return false;

        pipeline.IsWon = stage == "Won";
        pipeline.IsLost = stage == "Lost";

        if (pipeline.IsWon)
            probability = 100;
        else if (pipeline.IsLost)
            probability = 0;

        pipeline.Stage = stage;
        pipeline.Probability = probability;
        pipeline.UpdatedAt = DateTime.UtcNow;


        await _context.SaveChangesAsync();

        return true;
    }


    public async Task<bool> DeleteAsync(int id)
    {
        var userId = await RequireUserAsync();
        var pipeline = await _context.LeadPipelines
            .Where(x =>
                _context.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .FirstOrDefaultAsync(x => x.Id == id);

        if (pipeline == null)
            return false;


        _context.LeadPipelines.Remove(pipeline);

        await _context.SaveChangesAsync();

        return true;
    }
}
