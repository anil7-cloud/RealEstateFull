using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Core.Application.Services;

public class LeadDashboardService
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
            throw new UnauthorizedAccessException();

        await _access.RequireAsync(userId);
        return userId;
    }

    public LeadDashboardService(
        AppDbContext context,
        CrmAccessService access,
        IHttpContextAccessor http)
    {
        _context = context;
        _access = access;
        _http = http;
    }


    public async Task<LeadDashboard> GetSummaryAsync()
    {
        var userId = await RequireUserAsync();
        var dashboard = new LeadDashboard();

        dashboard.TotalLeads = await _access.OwnedLeads(userId).CountAsync();

        dashboard.NewLeads = await _access.OwnedLeads(userId)
            .Where(x => x.CreatedAt >= DateTime.UtcNow.AddDays(-30))
            .CountAsync();

        dashboard.ConvertedLeads = await _context.LeadPipelines
            .Where(x =>
                _access.OwnedLeads(userId)
                    .Any(l => l.Id == x.LeadId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .Where(x => x.IsWon)
            .Select(x => x.LeadId)
            .Distinct()
            .CountAsync();

        dashboard.LostLeads = await _context.LeadPipelines
            .Where(x =>
                _access.OwnedLeads(userId)
                    .Any(l => l.Id == x.LeadId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .Where(x => x.IsLost)
            .Select(x => x.LeadId)
            .Distinct()
            .CountAsync();

        dashboard.QualifiedLeads = await _context.LeadPipelines
            .Where(x =>
                _access.OwnedLeads(userId)
                    .Any(l => l.Id == x.LeadId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .Where(x => x.Probability >= 70)
            .Select(x => x.LeadId)
            .Distinct()
            .CountAsync();


        dashboard.ConversionRate =
            dashboard.TotalLeads == 0
            ? 0
            : (decimal)dashboard.ConvertedLeads /
              dashboard.TotalLeads * 100;


        dashboard.CreatedAt = DateTime.UtcNow;

        return dashboard;
    }


    public async Task<object> GetStatisticsAsync()
    {
        var userId = await RequireUserAsync();
        return new
        {
            TotalLeads = await _access.OwnedLeads(userId).CountAsync(),

            ActivePipeline =
                await _context.LeadPipelines
            .Where(x =>
                _access.OwnedLeads(userId)
                    .Any(l => l.Id == x.LeadId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
                .CountAsync(x => !x.IsWon && !x.IsLost),

            Meetings =
                await _context.LeadMeetings
            .Where(x =>
                _access.OwnedLeads(userId)
                    .Any(l => l.Id == x.LeadId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId))).CountAsync(),

            Calls =
                await _context.LeadCalls
            .Where(x =>
                _access.OwnedLeads(userId)
                    .Any(l => l.Id == x.LeadId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId))).CountAsync(),

            Tasks =
                await _context.LeadTasks
            .Where(x =>
                _access.OwnedLeads(userId)
                    .Any(l => l.Id == x.LeadId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId))).CountAsync()
        };
    }


    public async Task<object> GetPipelineAsync()
    {
        var userId = await RequireUserAsync();
        return await _context.LeadPipelines
            .Where(x =>
                _access.OwnedLeads(userId)
                    .Any(l => l.Id == x.LeadId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
            .GroupBy(x => x.Stage)
            .Select(x => new
            {
                Stage = x.Key,
                Count = x.Count()
            })
            .ToListAsync();
    }


    public async Task<object> GetPerformanceAsync()
    {
        var userId = await RequireUserAsync();
        return new
        {
            CompletedTasks =
                await _context.LeadTasks
            .Where(x =>
                _access.OwnedLeads(userId)
                    .Any(l => l.Id == x.LeadId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
                .CountAsync(x => x.IsCompleted),

            CompletedMeetings =
                await _context.LeadMeetings
            .Where(x =>
                _access.OwnedLeads(userId)
                    .Any(l => l.Id == x.LeadId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
                .CountAsync(x => x.Status == "Completed"),

            CompletedCalls =
                await _context.LeadCalls
            .Where(x =>
                _access.OwnedLeads(userId)
                    .Any(l => l.Id == x.LeadId) &&
                (!x.PropertyId.HasValue ||
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId.Value &&
                        p.AppUserId == userId)))
                .CountAsync(x => x.Status == "Completed")
        };
    }
}
