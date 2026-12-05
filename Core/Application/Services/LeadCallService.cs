using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Core.Application.Services;

public class LeadCallService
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


    public LeadCallService(
        AppDbContext context,
        CrmAccessService access,
        IHttpContextAccessor http)
    {
        _context = context;
        _access = access;
        _http = http;
    }


    public async Task<List<LeadCall>> GetAllAsync()
    {
        var userId = await RequireUserAsync();
        return await _context.LeadCalls
            .Where(x =>
                _context.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .OrderByDescending(x => x.CallDate)
            .ToListAsync();
    }


    public async Task<List<LeadCall>> GetByLeadAsync(int leadId)
    {
        var userId = await RequireUserAsync();
        return await _context.LeadCalls
            .Where(x =>
                _context.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .Where(x => x.LeadId == leadId)
            .OrderByDescending(x => x.CallDate)
            .ToListAsync();
    }


    public async Task<LeadCall> CreateAsync(LeadCall call)
    {
        var userId = await RequireUserAsync();
        call.CreatedAt = DateTime.UtcNow;
        call.CallDate = DateTime.UtcNow;
        call.Status = "Scheduled";

        await _access.RequireOwnershipAsync(
            userId, call.LeadId, call.PropertyId);

        call.Id = 0;
        call.UserId = userId;

        call.RecordingPath = string.Empty;
        call.UpdatedAt = null;

        _context.LeadCalls.Add(call);

        await _context.SaveChangesAsync();

        return call;
    }


    public async Task<bool> UpdateStatusAsync(
        int id,
        string status,
        string result)
    {
        var userId = await RequireUserAsync();
        var call = await _context.LeadCalls
            .Where(x =>
                _context.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .FirstOrDefaultAsync(x => x.Id == id);

        if (call == null)
            return false;


        call.Status = status;
        call.Result = result;
        call.UpdatedAt = DateTime.UtcNow;


        await _context.SaveChangesAsync();

        return true;
    }


    public async Task<bool> DeleteAsync(int id)
    {
        var userId = await RequireUserAsync();
        var call = await _context.LeadCalls
            .Where(x =>
                _context.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .FirstOrDefaultAsync(x => x.Id == id);

        if (call == null)
            return false;


        _context.LeadCalls.Remove(call);

        await _context.SaveChangesAsync();

        return true;
    }
}
