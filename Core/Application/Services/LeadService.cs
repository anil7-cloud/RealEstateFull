using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Core.Application.Services;

public class LeadService
{
    private readonly AppDbContext _context;

    public LeadService(AppDbContext context)
    {
        _context = context;
    }


    public async Task<List<Lead>> GetAllAsync(int userId)
    {
        return await _context.Leads.AsNoTracking()
            .Where(x => x.AppUserId == userId)
            .ToListAsync();
    }


    public async Task<Lead?> GetByIdAsync(int id, int userId)
    {
        return await _context.Leads
            .FirstOrDefaultAsync(x => x.Id == id && x.AppUserId == userId);
    }


    public async Task<Lead> CreateAsync(Lead lead, int userId)
    {

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        if (!await _context.Users.AnyAsync(x => x.Id == userId))
            throw new UnauthorizedAccessException();

        var packages = new
            REAL_ESTATE_CLEAN.Core.Application.Subscriptions.PackageService(
                _context);

        var plan = await packages.GetCurrentPlanAsync(userId);

        var used =
            await _context.Leads.CountAsync(
                x => x.AppUserId == userId)
            +
            await _context.CustomerLeads.CountAsync(
                x => x.OwnerUserId == userId);

        if (plan.CustomerLimit.HasValue &&
            used >= plan.CustomerLimit.Value)
        {
            throw new InvalidOperationException(
                "CUSTOMER_QUOTA_EXCEEDED");
        }

        lead.Id = 0;
        lead.AppUserId = userId;
        lead.CreatedAt = DateTime.UtcNow;

        _context.Leads.Add(lead);

        await _context.SaveChangesAsync();


        await transaction.CommitAsync();

        return lead;
    }


    public async Task<bool> DeleteAsync(int id, int userId)
    {
        var lead = await _context.Leads
            .FirstOrDefaultAsync(x => x.Id == id && x.AppUserId == userId);

        if (lead == null)
            return false;

        _context.Leads.Remove(lead);

        await _context.SaveChangesAsync();

        return true;
    }
}
