using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;
using REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

namespace REAL_ESTATE_CLEAN.Core.Application.Services;

public class CrmAccessService
{
    private readonly AppDbContext _db;
    private readonly FeatureAccessService _features;

    public CrmAccessService(
        AppDbContext db,
        FeatureAccessService features)
    {
        _db = db;
        _features = features;
    }

    public async Task RequireAsync(int userId)
    {
        if (userId <= 0 ||
            !await _features.CanAccessAsync(
                userId, PackageFeature.AdvancedCrm))
        {
            throw new UnauthorizedAccessException();
        }
    }

    public IQueryable<Lead> OwnedLeads(int userId)
    {
        return _db.Leads.Where(
            x => userId > 0 && x.AppUserId == userId);
    }

    public async Task RequireOwnershipAsync(
        int userId,
        int leadId,
        int? propertyId = null)
    {
        await RequireAsync(userId);

        if (!await OwnedLeads(userId)
            .AnyAsync(x => x.Id == leadId))
        {
            throw new UnauthorizedAccessException();
        }

        if (propertyId.HasValue &&
            !await _db.Properties.AnyAsync(x =>
                x.Id == propertyId.Value &&
                x.AppUserId == userId))
        {
            throw new UnauthorizedAccessException();
        }
    }
}
