using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

public enum PackageFeature
{
    Messaging,
    AdvancedCrm,
    AdvancedSearch,
    AiMatching,
    SalesAutomation,
    VirtualTour,
    AdvancedAi
}

public sealed class FeatureAccessService
{
    private readonly AppDbContext _db;
    private readonly PackageService _packages;

    public FeatureAccessService(
        AppDbContext db,
        PackageService packages)
    {
        _db = db;
        _packages = packages;
    }

    public async Task<bool> CanAccessAsync(
        int userId,
        PackageFeature feature)
    {
        if (userId <= 0)
            return false;

        if (!await _db.Users.AnyAsync(
            x => x.Id == userId))
            return false;

        var plan =
            await _packages.GetCurrentPlanAsync(userId);

        return feature switch
        {
            PackageFeature.Messaging
                => plan.Messaging,

            PackageFeature.AdvancedCrm
                => plan.AdvancedCrm,

            PackageFeature.AdvancedSearch
                => plan.AdvancedSearch,

            PackageFeature.AiMatching
                => plan.AiMatching,

            PackageFeature.SalesAutomation
                => plan.SalesAutomation,

            PackageFeature.VirtualTour
                => plan.VirtualTour,

            PackageFeature.AdvancedAi
                => plan.AdvancedAi,

            _ => false
        };
    }

    public async Task RequireAsync(
        int userId,
        PackageFeature feature)
    {
        if (!await CanAccessAsync(userId, feature))
        {
            throw new UnauthorizedAccessException(
                $"Bu özellik mevcut paketinizde kullanılamıyor. " +
                $"Gerekli paket: {RequiredPlan(feature)}.");
        }
    }

    public static string RequiredPlan(
        PackageFeature feature)
    {
        return feature switch
        {
            PackageFeature.Messaging => "Ücretsiz",
            PackageFeature.AdvancedCrm => "Standart",
            PackageFeature.AdvancedSearch => "Standart",
            PackageFeature.AiMatching => "Medium",
            PackageFeature.SalesAutomation => "Medium",
            PackageFeature.VirtualTour => "Premium",
            PackageFeature.AdvancedAi => "Premium",
            _ => "Bilinmiyor"
        };
    }
}
