using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Core.Application.Services;

public class LeadEmailService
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


    public LeadEmailService(
        AppDbContext context,
        CrmAccessService access,
        IHttpContextAccessor http)
    {
        _context = context;
        _access = access;
        _http = http;
    }


    public async Task<LeadEmail> CreateAsync(
        LeadEmail email)
    {
        var userId = await RequireUserAsync();
        email.CreatedAt = DateTime.UtcNow;
        email.Status = "Draft";

        await _access.RequireOwnershipAsync(
            userId, email.LeadId, email.PropertyId);

        email.Id = 0;
        email.UserId = userId;

        email.SentAt = null;
        email.HasAttachment = false;
        email.AttachmentPath = string.Empty;
        email.ErrorMessage = string.Empty;
        email.UpdatedAt = null;

        _context.LeadEmails.Add(email);

        await _context.SaveChangesAsync();

        return email;
    }


    public async Task<List<LeadEmail>> GetByLeadAsync(
        int leadId)
    {
        var userId = await RequireUserAsync();
        return await _context.LeadEmails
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



    public async Task<List<LeadEmail>> GetAllAsync()
    {
        var userId = await RequireUserAsync();
        return await _context.LeadEmails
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

    public async Task<LeadEmail?> GetByIdAsync(
        int id)
    {
        var userId = await RequireUserAsync();
        return await _context.LeadEmails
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


    public async Task<bool> SendAsync(
        int id)
    {
        var userId = await RequireUserAsync();
        var email = await _context.LeadEmails
            .Where(x =>
                _context.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .FirstOrDefaultAsync(x => x.Id == id);

        if (email == null)
            return false;


        return false;
    }


    public async Task<bool> UpdateAsync(
        LeadEmail updated)
    {
        var userId = await RequireUserAsync();
        var email = await _context.LeadEmails
            .Where(x =>
                _context.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .FirstOrDefaultAsync(x => x.Id == updated.Id);

        if (email == null)
            return false;


        email.Subject = updated.Subject;
        email.Body = updated.Body;
        email.RecipientEmail = updated.RecipientEmail;
        email.Status = "Draft";
        email.UpdatedAt = DateTime.UtcNow;


        await _context.SaveChangesAsync();

        return true;
    }


    public async Task<bool> DeleteAsync(
        int id)
    {
        var userId = await RequireUserAsync();
        var email = await _context.LeadEmails
            .Where(x =>
                _context.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .FirstOrDefaultAsync(x => x.Id == id);

        if (email == null)
            return false;


        _context.LeadEmails.Remove(email);

        await _context.SaveChangesAsync();

        return true;
    }
}
