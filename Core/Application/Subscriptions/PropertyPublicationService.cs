using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

public sealed class PropertyPublicationService
{
    private readonly AppDbContext _db;
    private readonly PropertyQuotaService _quota;
    private readonly FeatureAccessService _features;


    public PropertyPublicationService(
        AppDbContext db,
        PropertyQuotaService quota,
        FeatureAccessService features)
    {
        _db = db;
        _quota = quota;
        _features = features;

    }

    public async Task<Property> PublishAsync(
        Property property,
        int userId,
        Func<Property, Task>? afterInsert = null)
    {
        if (userId <= 0)
            throw new InvalidOperationException(
                "İlan eklemek için giriş yapmalısınız.");

        if (property.Id != 0)
            throw new InvalidOperationException(
                "Bu ilan zaten oluşturulmuş.");

        if (string.IsNullOrWhiteSpace(property.Title) ||
            string.IsNullOrWhiteSpace(property.Location) ||
            string.IsNullOrWhiteSpace(property.City) ||
            property.Price <= 0)
        {
            throw new InvalidOperationException(
                "İlan bilgileri eksik veya geçersiz.");
        }

        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        try
        {
            if (property.IsPremium &&
                !await _features.CanAccessAsync(
                    userId, PackageFeature.VirtualTour))
            {
                throw new InvalidOperationException(
                    "Premium ilan özelliği Premium pakete özeldir.");
            }

            var quota = await _quota.GetQuotaAsync(userId);

            if (!quota.CanPublish)
            {
                throw new InvalidOperationException(
                    $"{quota.PlanName} paketinin yıllık ilan " +
                    $"limitine ulaştınız. Kullanılan: {quota.Used}, " +
                    $"Limit: {quota.AnnualLimit}. " +
                    "Paketinizi yükseltebilirsiniz.");
            }

            property.AppUserId = userId;
            property.CreatedAt = DateTime.UtcNow;
            property.IsActive = true;
            property.ViewCount = 0;

            _db.Properties.Add(property);

            await _db.SaveChangesAsync();

            _db.PropertyPublicationUsages.Add(
                new PropertyPublicationUsage
                {
                    UserId = userId,
                    PropertyId = property.Id,
                    PlanCode = quota.PlanCode,
                    CreatedAt = property.CreatedAt
                });

            if (afterInsert != null)
                await afterInsert(property);

            await _db.SaveChangesAsync();

            await transaction.CommitAsync();

            return property;
        }
        catch
        {
            await transaction.RollbackAsync();
            _db.ChangeTracker.Clear();
            throw;
        }
    }
}
