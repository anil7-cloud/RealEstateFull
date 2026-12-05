using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Core.Application.Services;

public class LeadActivityService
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


    public LeadActivityService(
        AppDbContext context,
        CrmAccessService access,
        IHttpContextAccessor http)
    {
        _context = context;
        _access = access;
        _http = http;
    }


    public async Task<List<LeadActivity>> GetAllAsync()
    {
        var userId = await RequireUserAsync();
        return await _context.LeadActivities
            .Where(x =>
                _context.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .OrderByDescending(x => x.ActivityDate)
            .ToListAsync();
    }


    public async Task<List<LeadActivity>> GetByLeadAsync(int leadId)
    {
        var userId = await RequireUserAsync();
        return await _context.LeadActivities
            .Where(x =>
                _context.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .Where(x => x.LeadId == leadId)
            .OrderByDescending(x => x.ActivityDate)
            .ToListAsync();
    }


    public async Task<LeadActivity> CreateAsync(LeadActivity activity)
    {
        var userId = await RequireUserAsync();
        activity.CreatedAt = DateTime.UtcNow;
        activity.ActivityDate = DateTime.UtcNow;

        await _access.RequireOwnershipAsync(
            userId, activity.LeadId, activity.PropertyId);

        activity.Id = 0;
        activity.UserId = userId;

        activity.IsCompleted = false;
        activity.Result = "Pending";
        activity.UpdatedAt = null;

        _context.LeadActivities.Add(activity);

        await _context.SaveChangesAsync();

        return activity;
    }


    public async Task<bool> CompleteAsync(int id, string result)
    {
        var userId = await RequireUserAsync();
        var activity = await _context.LeadActivities
            .Where(x =>
                _context.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .FirstOrDefaultAsync(x => x.Id == id);

        if (activity == null)
            return false;


        activity.Result = result;
        activity.IsCompleted = true;
        activity.UpdatedAt = DateTime.UtcNow;


        await _context.SaveChangesAsync();

        return true;
    }


    public async Task<bool> DeleteAsync(int id)
    {
        var userId = await RequireUserAsync();
        var activity = await _context.LeadActivities
            .Where(x =>
                _context.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .FirstOrDefaultAsync(x => x.Id == id);

        if (activity == null)
            return false;


        _context.LeadActivities.Remove(activity);

        await _context.SaveChangesAsync();

        return true;
    }
}
