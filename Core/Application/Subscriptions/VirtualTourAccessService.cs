using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

public sealed class VirtualTourAccessService
{
    private readonly AppDbContext _db;
    private readonly FeatureAccessService _features;

    public VirtualTourAccessService(
        AppDbContext db,
        FeatureAccessService features)
    {
        _db = db;
        _features = features;
    }

    public async Task<bool> CanManagePropertyAsync(
        int userId,
        int propertyId)
    {
        if (userId <= 0 || propertyId <= 0)
            return false;

        var ownsProperty = await _db.Properties
            .AsNoTracking()
            .AnyAsync(x =>
                x.Id == propertyId &&
                x.AppUserId == userId);

        if (!ownsProperty)
            return false;

        return await _features.CanAccessAsync(
            userId,
            PackageFeature.VirtualTour);
    }

    public async Task<bool> CanManageTourAsync(
        int userId,
        Guid tourId)
    {
        var propertyId = await _db.PropertyVirtualTours
            .AsNoTracking()
            .Where(x => x.Id == tourId)
            .Select(x => (int?)x.PropertyId)
            .FirstOrDefaultAsync();

        return propertyId.HasValue &&
            await CanManagePropertyAsync(
                userId,
                propertyId.Value);
    }

    public async Task<bool> CanManageSceneAsync(
        int userId,
        Guid sceneId)
    {
        var tourId = await _db.PropertyVirtualTourScenes
            .AsNoTracking()
            .Where(x => x.Id == sceneId)
            .Select(x => (Guid?)x.VirtualTourId)
            .FirstOrDefaultAsync();

        return tourId.HasValue &&
            await CanManageTourAsync(
                userId,
                tourId.Value);
    }

    public async Task<bool> CanManageHotspotAsync(
        int userId,
        Guid hotspotId)
    {
        var sceneId = await _db.PropertyVirtualTourHotspots
            .AsNoTracking()
            .Where(x => x.Id == hotspotId)
            .Select(x => (Guid?)x.SceneId)
            .FirstOrDefaultAsync();

        return sceneId.HasValue &&
            await CanManageSceneAsync(
                userId,
                sceneId.Value);
    }


    public async Task<bool> CanViewPropertyAsync(
        int? userId,
        int propertyId)
    {
        return await _db.Properties
            .AsNoTracking()
            .AnyAsync(x =>
                x.Id == propertyId &&
                (
                    x.IsActive ||
                    (
                        userId.HasValue &&
                        userId.Value > 0 &&
                        x.AppUserId == userId.Value
                    )
                ));
    }

    public async Task<bool> CanViewTourAsync(
        int? userId,
        Guid tourId)
    {
        if (tourId == Guid.Empty)
            return false;

        var tour = await _db.PropertyVirtualTours
            .AsNoTracking()
            .Where(x => x.Id == tourId)
            .Select(x => new
            {
                x.PropertyId,
                x.IsActive,
                x.IsPublished
            })
            .FirstOrDefaultAsync();

        if (tour == null)
            return false;

        var property = await _db.Properties
            .AsNoTracking()
            .Where(x => x.Id == tour.PropertyId)
            .Select(x => new
            {
                x.AppUserId,
                x.IsActive
            })
            .FirstOrDefaultAsync();

        if (property == null)
            return false;

        if (userId.HasValue &&
            userId.Value > 0 &&
            property.AppUserId == userId.Value)
        {
            return true;
        }

        return property.IsActive &&
               tour.IsActive &&
               tour.IsPublished;
    }



    public async Task<bool> IsTourOwnerAsync(
        int? userId,
        Guid tourId)
    {
        if (!userId.HasValue || userId.Value <= 0)
            return false;

        return await _db.PropertyVirtualTours
            .AsNoTracking()
            .AnyAsync(t =>
                t.Id == tourId &&
                _db.Properties.Any(p =>
                    p.Id == t.PropertyId &&
                    p.AppUserId == userId.Value));
    }

}
