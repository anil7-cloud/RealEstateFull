using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using REAL_ESTATE_CLEAN.Core.Persistence;
using REAL_ESTATE_CLEAN.Core.Application.DTOs.Property;
using REAL_ESTATE_CLEAN.Core.Application.Interfaces.Services;
using REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

namespace REAL_ESTATE_CLEAN.Core.Application.Services;

public class PropertyAiCustomerSalesLeadForecastCoreService
    : IPropertyAiCustomerSalesLeadForecastCoreService
{
    private readonly AppDbContext _db;
    private readonly IHttpContextAccessor _http;
    private readonly FeatureAccessService _features;

    public PropertyAiCustomerSalesLeadForecastCoreService(
        AppDbContext db,
        IHttpContextAccessor http,
        FeatureAccessService features)
    {
        _db = db;
        _http = http;
        _features = features;
    }

    private async Task ValidateAsync(int userId)
    {
        var principal = _http.HttpContext?.User;

        if (principal?.Identity?.IsAuthenticated != true ||
            !int.TryParse(
                principal.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                out var currentId) ||
            currentId <= 0 ||
            currentId != userId)
        {
            throw new UnauthorizedAccessException();
        }

        if (!await _features.CanAccessAsync(
            userId, PackageFeature.SalesAutomation))
        {
            throw new UnauthorizedAccessException();
        }
    }

    private async Task<(int Total, int Active,
        int Qualified, decimal Score)> ReadMetricsAsync(int userId)
    {
        await ValidateAsync(userId);

        var customers = await _db.CustomerLeads
            .AsNoTracking()
            .Where(x => x.OwnerUserId == userId)
            .Select(x => x.Status)
            .ToListAsync();

        var scores = await _db.Set<PropertyCustomerMatch>()
            .AsNoTracking()
            .Where(x =>
                _db.Properties.Any(p =>
                    p.Id == x.PropertyId &&
                    p.AppUserId == userId) &&
                _db.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId))
            .Select(x => x.MatchScore)
            .ToListAsync();

        return (
            customers.Count,
            customers.Count(x =>
                x == "New" ||
                x == "Contacted" ||
                x == "Interested" ||
                x == "Negotiation"),
            customers.Count(x =>
                x == "Interested" ||
                x == "Negotiation"),
            scores.Count == 0
                ? 0m
                : Math.Round(scores.Average(), 2)
        );
    }

    public async Task<PropertyAiCustomerSalesLeadForecastDto>
        GetForecastAsync(int userId)
    {
        var m = await ReadMetricsAsync(userId);

        return new PropertyAiCustomerSalesLeadForecastDto
        {
            UserId = userId,
            ForecastPeriod = "Unavailable",
            ForecastAnalysis =
                $"Toplam musteri: {m.Total}. " +
                $"Aktif musteri: {m.Active}. " +
                $"Ortalama eslesme puani: {m.Score}. " +
                "Dogrulanmis satis gecmisi olmadan " +
                "gelir ve donusum tahmini yapilamaz."
        };
    }

    public async Task<PropertyAiCustomerSalesLeadForecastAnalysisDto>
        GetAnalysisAsync(int userId)
    {
        var m = await ReadMetricsAsync(userId);

        return new PropertyAiCustomerSalesLeadForecastAnalysisDto
        {
            UserId = userId,
            AnalysisType = "CustomerMatching",
            AnalysisScore = m.Score,
            AnalysisResult =
                $"Toplam: {m.Total}, Aktif: {m.Active}, " +
                $"Nitelikli: {m.Qualified}",
            Recommendation =
                "Ilgilenen ve gorusme asamasindaki " +
                "musterileri takip edin."
        };
    }

    public async Task<PropertyAiCustomerSalesLeadForecastDashboardDto>
        GetDashboardAsync(int userId)
    {
        var m = await ReadMetricsAsync(userId);

        return new PropertyAiCustomerSalesLeadForecastDashboardDto
        {
            UserId = userId,
            TotalLeads = m.Total,
            ActiveLeads = m.Active,
            DashboardSummary =
                "Gercek musteri istatistikleri. " +
                "Satis donusumu ve gelir tahmini mevcut degil."
        };
    }

    public async Task<PropertyAiCustomerSalesLeadForecastMetricsDto>
        GetMetricsAsync(int userId)
    {
        var m = await ReadMetricsAsync(userId);

        return new PropertyAiCustomerSalesLeadForecastMetricsDto
        {
            UserId = userId,
            TotalLeads = m.Total,
            QualifiedLeads = m.Qualified,
            AverageLeadScore = m.Score
        };
    }
}
