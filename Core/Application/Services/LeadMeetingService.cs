using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Core.Application.Services;

public class LeadMeetingService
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


    public LeadMeetingService(
        AppDbContext context,
        CrmAccessService access,
        IHttpContextAccessor http)
    {
        _context = context;
        _access = access;
        _http = http;
    }


    public async Task<List<LeadMeeting>> GetAllAsync()
    {
        var userId = await RequireUserAsync();
        return await _context.LeadMeetings
            .Where(x =>
                _context.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .OrderByDescending(x => x.StartTime)
            .ToListAsync();
    }


    public async Task<LeadMeeting?> GetByIdAsync(int id)
    {
        var userId = await RequireUserAsync();
        return await _context.LeadMeetings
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


    public async Task<List<LeadMeeting>> GetByLeadAsync(int leadId)
    {
        var userId = await RequireUserAsync();
        return await _context.LeadMeetings
            .Where(x =>
                _context.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .Where(x => x.LeadId == leadId)
            .OrderBy(x => x.StartTime)
            .ToListAsync();
    }


    public async Task<LeadMeeting> CreateAsync(
        LeadMeeting meeting)
    {
        var userId = await RequireUserAsync();
        meeting.CreatedAt = DateTime.UtcNow;
        meeting.Status = "Scheduled";

        await _access.RequireOwnershipAsync(
            userId, meeting.LeadId, meeting.PropertyId);

        meeting.Id = 0;
        meeting.UserId = userId;

        meeting.ReminderSent = false;
        meeting.UpdatedAt = null;

        _context.LeadMeetings.Add(meeting);

        await _context.SaveChangesAsync();

        return meeting;
    }


    public async Task<bool> UpdateStatusAsync(
        int id,
        string status)
    {
        var userId = await RequireUserAsync();
        var meeting = await _context.LeadMeetings
            .Where(x =>
                _context.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .FirstOrDefaultAsync(x => x.Id == id);

        if (meeting == null)
            return false;


        meeting.Status = status;
        meeting.UpdatedAt = DateTime.UtcNow;


        await _context.SaveChangesAsync();

        return true;
    }


    public async Task<bool> CompleteAsync(int id)
    {
        var userId = await RequireUserAsync();
        var meeting = await _context.LeadMeetings
            .Where(x =>
                _context.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .FirstOrDefaultAsync(x => x.Id == id);

        if (meeting == null)
            return false;


        meeting.Status = "Completed";
        meeting.UpdatedAt = DateTime.UtcNow;


        await _context.SaveChangesAsync();

        return true;
    }


    public async Task<bool> CancelAsync(int id)
    {
        var userId = await RequireUserAsync();
        var meeting = await _context.LeadMeetings
            .Where(x =>
                _context.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .FirstOrDefaultAsync(x => x.Id == id);

        if (meeting == null)
            return false;


        meeting.Status = "Cancelled";
        meeting.UpdatedAt = DateTime.UtcNow;


        await _context.SaveChangesAsync();

        return true;
    }


    public async Task<bool> DeleteAsync(int id)
    {
        var userId = await RequireUserAsync();
        var meeting = await _context.LeadMeetings
            .Where(x =>
                _context.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .FirstOrDefaultAsync(x => x.Id == id);

        if (meeting == null)
            return false;


        _context.LeadMeetings.Remove(meeting);

        await _context.SaveChangesAsync();

        return true;
    }
}
