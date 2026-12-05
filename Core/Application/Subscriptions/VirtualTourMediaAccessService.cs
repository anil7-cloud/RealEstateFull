using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

public sealed class VirtualTourMediaAccessService
{
    private readonly AppDbContext _db;

    public VirtualTourMediaAccessService(
        AppDbContext db)
    {
        _db = db;
    }

    public async Task<bool> CanAccessAsync(
        int? userId,
        int propertyId,
        string mediaUrl,
        CancellationToken cancellationToken = default)
    {
        if (propertyId <= 0 ||
            string.IsNullOrWhiteSpace(mediaUrl))
        {
            return false;
        }

        if (!IsValidMediaPath(propertyId, mediaUrl))
            return false;

        var property = await _db.Properties
            .AsNoTracking()
            .Where(x => x.Id == propertyId)
            .Select(x => new
            {
                x.AppUserId,
                x.IsActive
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (property == null)
            return false;

        if (userId.HasValue &&
            userId.Value > 0 &&
            property.AppUserId == userId.Value)
        {
            return true;
        }

        if (!property.IsActive)
            return false;

        var publishedTours = _db.PropertyVirtualTours
            .AsNoTracking()
            .Where(x =>
                x.PropertyId == propertyId &&
                x.IsActive &&
                x.IsPublished);

        if (await publishedTours.AnyAsync(
            x => x.ThumbnailUrl == mediaUrl,
            cancellationToken))
        {
            return true;
        }

        var publishedTourIds =
            publishedTours.Select(x => x.Id);

        if (await _db.PropertyVirtualTourScenes
            .AsNoTracking()
            .AnyAsync(x =>
                publishedTourIds.Contains(
                    x.VirtualTourId) &&
                (
                    x.PanoramaUrl == mediaUrl ||
                    x.ThumbnailUrl == mediaUrl
                ),
                cancellationToken))
        {
            return true;
        }

        return await _db.PropertyThreeDimensionalModels
            .AsNoTracking()
            .AnyAsync(x =>
                publishedTourIds.Contains(
                    x.VirtualTourId) &&
                (
                    x.ModelUrl == mediaUrl ||
                    x.PosterUrl == mediaUrl
                ),
                cancellationToken);
    }

    public static bool IsValidMediaPath(
        int propertyId,
        string mediaUrl)
    {
        if (propertyId <= 0 ||
            string.IsNullOrWhiteSpace(mediaUrl) ||
            mediaUrl.Length > 1024)
        {
            return false;
        }

        var pattern =
            $@"\A/uploads/property-tours/{propertyId}/(panoramas|models)/[A-Za-z0-9_-]+\.[A-Za-z0-9]+\z";

        if (!System.Text.RegularExpressions.Regex.IsMatch(
            mediaUrl,
            pattern,
            System.Text.RegularExpressions.RegexOptions.CultureInvariant))
        {
            return false;
        }

        var extension =
            Path.GetExtension(mediaUrl)
                .ToLowerInvariant();

        if (mediaUrl.StartsWith(
            $"/uploads/property-tours/{propertyId}/panoramas/",
            StringComparison.Ordinal))
        {
            return extension is
                ".jpg" or
                ".jpeg" or
                ".png" or
                ".webp";
        }

        return extension is ".glb" or ".gltf";
    }


    public async Task<bool> CanAccessLegacyPanoramaAsync(
        int? userId,
        int propertyId,
        string mediaUrl,
        CancellationToken cancellationToken = default)
    {
        if (!IsValidLegacyPanoramaPath(propertyId, mediaUrl))
            return false;

        var property = await _db.Properties
            .AsNoTracking()
            .Where(x => x.Id == propertyId)
            .Select(x => new
            {
                x.AppUserId,
                x.IsActive
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (property is null)
            return false;

        if (userId.HasValue &&
            userId.Value > 0 &&
            property.AppUserId == userId.Value)
        {
            return true;
        }

        if (!property.IsActive)
            return false;

        return await _db.PropertyMedia
            .AsNoTracking()
            .AnyAsync(
                x => x.PropertyId == propertyId &&
                     x.IsActive &&
                     x.MediaType == "Panorama360" &&
                     (x.MediaUrl == mediaUrl ||
                      x.ThumbnailUrl == mediaUrl),
                cancellationToken);
    }

    public static bool IsValidLegacyPanoramaPath(
        int propertyId,
        string mediaUrl)
    {
        if (propertyId <= 0 ||
            string.IsNullOrWhiteSpace(mediaUrl) ||
            mediaUrl.Length > 1024)
        {
            return false;
        }

        var pattern =
            $@"\A/uploads/properties/{propertyId}/360/[A-Za-z0-9_-]+\.[A-Za-z0-9]+\z";

        if (!System.Text.RegularExpressions.Regex.IsMatch(
                mediaUrl,
                pattern,
                System.Text.RegularExpressions.RegexOptions.CultureInvariant))
        {
            return false;
        }

        return Path.GetExtension(mediaUrl)
            .ToLowerInvariant() is
                ".jpg" or ".jpeg" or ".png" or ".webp";
    }

}
