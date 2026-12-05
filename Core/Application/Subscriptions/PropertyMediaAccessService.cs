using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

public class PropertyMediaAccessService
{
    private readonly AppDbContext _db;

    public PropertyMediaAccessService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<bool> CanManagePropertyAsync(
        int? userId,
        int propertyId,
        CancellationToken cancellationToken = default)
    {
        if (!userId.HasValue ||
            userId.Value <= 0 ||
            propertyId <= 0)
        {
            return false;
        }

        return await _db.Properties
            .AsNoTracking()
            .AnyAsync(
                x => x.Id == propertyId &&
                     x.AppUserId == userId.Value,
                cancellationToken);
    }

    public async Task<bool> CanManageMediaAsync(
        int? userId,
        int mediaId,
        CancellationToken cancellationToken = default)
    {
        if (!userId.HasValue ||
            userId.Value <= 0 ||
            mediaId <= 0)
        {
            return false;
        }

        return await _db.PropertyMedia
            .AsNoTracking()
            .AnyAsync(
                m => m.Id == mediaId &&
                     _db.Properties.Any(
                         p => p.Id == m.PropertyId &&
                              p.AppUserId == userId.Value),
                cancellationToken);
    }

    public async Task<bool> CanViewPropertyAsync(
        int? userId,
        int propertyId,
        CancellationToken cancellationToken = default)
    {
        if (propertyId <= 0)
        {
            return false;
        }

        var viewerId = userId.GetValueOrDefault();

        return await _db.Properties
            .AsNoTracking()
            .AnyAsync(
                p => p.Id == propertyId &&
                     (p.IsActive ||
                      (viewerId > 0 && p.AppUserId == viewerId)),
                cancellationToken);
    }
}
