using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Core.Application.Services;

public class LeadSmsService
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


    public LeadSmsService(
        AppDbContext context,
        CrmAccessService access,
        IHttpContextAccessor http)
    {
        _context = context;
        _access = access;
        _http = http;
    }


    public async Task<List<LeadSms>> GetAllAsync()
    {
        var userId = await RequireUserAsync();
        return await _context.LeadSms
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


    public async Task<List<LeadSms>> GetByLeadAsync(int leadId)
    {
        var userId = await RequireUserAsync();
        return await _context.LeadSms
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


    public async Task<LeadSms> CreateAsync(LeadSms sms)
    {
        var userId = await RequireUserAsync();
        sms.CreatedAt = DateTime.UtcNow;
        sms.Status = "Draft";

        await _access.RequireOwnershipAsync(
            userId, sms.LeadId, sms.PropertyId);

        sms.Id = 0;
        sms.UserId = userId;

        sms.SentAt = null;
        sms.Provider = string.Empty;
        sms.ProviderMessageId = string.Empty;
        sms.ErrorMessage = string.Empty;
        sms.UpdatedAt = null;

        _context.LeadSms.Add(sms);

        await _context.SaveChangesAsync();

        return sms;
    }


    public async Task<bool> UpdateStatusAsync(int id, string status)
    {
        var userId = await RequireUserAsync();
        var sms = await _context.LeadSms
            .Where(x =>
                _context.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .FirstOrDefaultAsync(x => x.Id == id);

        if (sms == null)
            return false;


        if (status != "Draft" &&
            status != "Cancelled")
            return false;

        sms.Status = status;
        sms.UpdatedAt = DateTime.UtcNow;





        await _context.SaveChangesAsync();

        return true;
    }


    public async Task<bool> DeleteAsync(int id)
    {
        var userId = await RequireUserAsync();
        var sms = await _context.LeadSms
            .Where(x =>
                _context.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .FirstOrDefaultAsync(x => x.Id == id);

        if (sms == null)
            return false;


        _context.LeadSms.Remove(sms);

        await _context.SaveChangesAsync();

        return true;
    }
}
