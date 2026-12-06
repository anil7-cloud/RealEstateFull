using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Core.Application.Services;

public class LeadTaskService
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


    public LeadTaskService(
        AppDbContext context,
        CrmAccessService access,
        IHttpContextAccessor http)
    {
        _context = context;
        _access = access;
        _http = http;
    }


    public async Task<List<LeadTask>> GetAllAsync()
    {
        var userId = await RequireUserAsync();
        return await _context.LeadTasks
            .Where(x =>
                _context.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .OrderByDescending(x => x.DueDate)
            .ToListAsync();
    }


    public async Task<List<LeadTask>> GetByLeadAsync(int leadId)
    {
        var userId = await RequireUserAsync();
        return await _context.LeadTasks
            .Where(x =>
                _context.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .Where(x => x.LeadId == leadId)
            .OrderByDescending(x => x.DueDate)
            .ToListAsync();
    }


    public async Task<LeadTask> CreateAsync(LeadTask task)
    {
        var userId = await RequireUserAsync();

        return await CreateForVerifiedOwnerAsync(
            task, userId);
    }

    internal async Task<LeadTask> CreateForVerifiedOwnerAsync(
        LeadTask task, int userId)
    {
        await _access.RequireAsync(userId);

        task.CreatedAt = DateTime.UtcNow;
        task.Status = "Pending";

        await _access.RequireOwnershipAsync(
            userId, task.LeadId, task.PropertyId);

        task.Id = 0;
        task.AssignedUserId = userId;

        task.IsCompleted = false;
        task.CompletedAt = null;
        task.CompletionNote = string.Empty;
        task.UpdatedAt = null;

        _context.LeadTasks.Add(task);

        await _context.SaveChangesAsync();

        return task;
    }


    public async Task<bool> CompleteAsync(int id, string note)
    {
        var userId = await RequireUserAsync();
        var task = await _context.LeadTasks
            .Where(x =>
                _context.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .FirstOrDefaultAsync(x => x.Id == id);

        if (task == null)
            return false;


        task.Status = "Completed";
        task.IsCompleted = true;
        task.CompletionNote = note;
        task.CompletedAt = DateTime.UtcNow;
        task.UpdatedAt = DateTime.UtcNow;


        await _context.SaveChangesAsync();

        return true;
    }


    public async Task<bool> DeleteAsync(int id)
    {
        var userId = await RequireUserAsync();
        var task = await _context.LeadTasks
            .Where(x =>
                _context.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .FirstOrDefaultAsync(x => x.Id == id);

        if (task == null)
            return false;


        _context.LeadTasks.Remove(task);

        await _context.SaveChangesAsync();

        return true;
    }
}
