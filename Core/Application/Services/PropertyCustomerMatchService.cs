using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Application.DTOs.Property;
using REAL_ESTATE_CLEAN.Core.Application.Interfaces.Services;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Core.Application.Services
{
    public class PropertyCustomerMatchService : IPropertyCustomerMatchService
    {
        private readonly AppDbContext _context;
        private readonly REAL_ESTATE_CLEAN.Services.Ai.AutomationBackgroundOwner? _backgroundOwner;


        private readonly Microsoft.AspNetCore.Http.IHttpContextAccessor _http;
        private readonly REAL_ESTATE_CLEAN.Core.Application.Subscriptions.FeatureAccessService _features;

        public PropertyCustomerMatchService(
            AppDbContext context,
            Microsoft.AspNetCore.Http.IHttpContextAccessor http,
            REAL_ESTATE_CLEAN.Core.Application.Subscriptions.FeatureAccessService features,
            REAL_ESTATE_CLEAN.Services.Ai.AutomationBackgroundOwner? backgroundOwner = null)
        {
            _context = context;
            _http = http;
            _features = features;
            _backgroundOwner = backgroundOwner;
        }

        private async Task<int> RequireUserAsync(bool allowBackground = false)
        {
            if (allowBackground &&
                _http.HttpContext == null &&
                _backgroundOwner?.UserId is int ownerId)
            {
                if (!await _features.CanAccessAsync(
                    ownerId,
                    REAL_ESTATE_CLEAN.Core.Application.Subscriptions.PackageFeature.AiMatching))
                    throw new UnauthorizedAccessException();

                return ownerId;
            }

            var principal = _http.HttpContext?.User;

            if (principal?.Identity?.IsAuthenticated != true ||
                !int.TryParse(
                    principal.FindFirst(
                        System.Security.Claims.ClaimTypes.NameIdentifier
                    )?.Value, out var userId) ||
                userId <= 0)
                throw new UnauthorizedAccessException();

            if (!await _features.CanAccessAsync(
                userId,
                REAL_ESTATE_CLEAN.Core.Application.Subscriptions.PackageFeature.AiMatching))
                throw new UnauthorizedAccessException(
                    "AI matching subscription required.");

            return userId;
        }

        private IQueryable<PropertyCustomerMatch> OwnedMatches(int userId)
        {
            return _context.Set<PropertyCustomerMatch>()
                .Where(x =>
                    _context.Properties.Any(p =>
                        p.Id == x.PropertyId &&
                        p.AppUserId == userId) &&
                    _context.Leads.Any(l =>
                        l.Id == x.LeadId &&
                        l.AppUserId == userId));
        }

        private async Task RequireOwnershipAsync(
            int userId, int propertyId, int leadId)
        {
            if (!await _context.Properties.AnyAsync(p =>
                    p.Id == propertyId &&
                    p.AppUserId == userId) ||
                !await _context.Leads.AnyAsync(l =>
                    l.Id == leadId &&
                    l.AppUserId == userId))
                throw new UnauthorizedAccessException(
                    "Record access denied.");
        }

        public async Task<List<PropertyCustomerMatchDto>> GetAllAsync()
        {
            var userId = await RequireUserAsync(allowBackground: true);
            var rows = await OwnedMatches(userId)
                .AsNoTracking()
                .ToListAsync();

            return rows
                .OrderByDescending(x => x.MatchScore)
                .ThenByDescending(x => x.UpdatedAt ?? x.CreatedAt)
                .Select(ToDto)
                .ToList();
        }

        public async Task<PropertyCustomerMatchDto?> GetByIdAsync(int id)
        {
            var userId = await RequireUserAsync(allowBackground: true);
            var entity = await OwnedMatches(userId)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id);

            return entity == null
                ? null
                : ToDto(entity);
        }

        public async Task<List<PropertyCustomerMatchDto>> GetByLeadIdAsync(
            int leadId)
        {
            var userId = await RequireUserAsync(allowBackground: true);
            var rows = await OwnedMatches(userId)
                .AsNoTracking()
                .Where(x => x.LeadId == leadId)
                .ToListAsync();

            return rows
                .OrderByDescending(x => x.MatchScore)
                .ThenByDescending(x => x.UpdatedAt ?? x.CreatedAt)
                .Select(ToDto)
                .ToList();
        }

        public async Task<List<PropertyCustomerMatchDto>> GetByPropertyIdAsync(
            int propertyId)
        {
            var userId = await RequireUserAsync(allowBackground: true);
            var rows = await OwnedMatches(userId)
                .AsNoTracking()
                .Where(x => x.PropertyId == propertyId)
                .ToListAsync();

            return rows
                .OrderByDescending(x => x.MatchScore)
                .ThenByDescending(x => x.UpdatedAt ?? x.CreatedAt)
                .Select(ToDto)
                .ToList();
        }

        public async Task<PropertyCustomerMatchDto?>
            GetByPropertyAndLeadAsync(
                int propertyId,
                int leadId)
        {
            var userId = await RequireUserAsync(allowBackground: true);
            var entity = await OwnedMatches(userId)
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.PropertyId == propertyId &&
                    x.LeadId == leadId);

            return entity == null
                ? null
                : ToDto(entity);
        }

        public async Task<PropertyCustomerMatchDto> CreateAsync(
            PropertyCustomerMatchDto request)
        {
            var userId = await RequireUserAsync();
            await RequireOwnershipAsync(
                userId, request.PropertyId, request.LeadId);

            var entity = new PropertyCustomerMatch
            {
                PropertyId = request.PropertyId,
                LeadId = request.LeadId,
                MatchScore = NormalizeScore(request.MatchScore),
                PriceMatched = request.PriceMatched,
                LocationMatched = request.LocationMatched,
                PropertyTypeMatched = request.PropertyTypeMatched,
                RoomCountMatched = request.RoomCountMatched,
                SizeMatched = request.SizeMatched,
                MatchReason = request.MatchReason,
                Status = string.IsNullOrWhiteSpace(request.Status)
                    ? "New"
                    : request.Status,
                CreatedAt = DateTime.UtcNow
            };

            _context
                .Set<PropertyCustomerMatch>()
                .Add(entity);

            await _context.SaveChangesAsync();

            return ToDto(entity);
        }

        public async Task<PropertyCustomerMatchDto?> UpdateAsync(
            int id,
            PropertyCustomerMatchDto request)
        {
            var userId = await RequireUserAsync();
            var entity = await OwnedMatches(userId)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (entity == null)
                return null;

            await RequireOwnershipAsync(
                userId, request.PropertyId, request.LeadId);

            entity.PropertyId = request.PropertyId;
            entity.LeadId = request.LeadId;
            entity.MatchScore = NormalizeScore(request.MatchScore);
            entity.PriceMatched = request.PriceMatched;
            entity.LocationMatched = request.LocationMatched;
            entity.PropertyTypeMatched = request.PropertyTypeMatched;
            entity.RoomCountMatched = request.RoomCountMatched;
            entity.SizeMatched = request.SizeMatched;
            entity.MatchReason = request.MatchReason;
            entity.Status = request.Status;
            entity.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return ToDto(entity);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var userId = await RequireUserAsync();
            var entity = await OwnedMatches(userId)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (entity == null)
                return false;

            _context
                .Set<PropertyCustomerMatch>()
                .Remove(entity);

            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<List<PropertyCustomerMatchDto>>
            GetBestMatchesForLeadAsync(
                int leadId,
                int limit = 10)
        {
            var userId = await RequireUserAsync(allowBackground: true);
            limit = NormalizeLimit(limit);

            var rows = await OwnedMatches(userId)
                .AsNoTracking()
                .Where(x => x.LeadId == leadId)
                .ToListAsync();

            return rows
                .OrderByDescending(x => x.MatchScore)
                .ThenByDescending(x => x.UpdatedAt ?? x.CreatedAt)
                .Take(limit)
                .Select(ToDto)
                .ToList();
        }

        public async Task<List<PropertyCustomerMatchDto>>
            GetBestLeadsForPropertyAsync(
                int propertyId,
                int limit = 10)
        {
            var userId = await RequireUserAsync(allowBackground: true);
            limit = NormalizeLimit(limit);

            var rows = await OwnedMatches(userId)
                .AsNoTracking()
                .Where(x => x.PropertyId == propertyId)
                .ToListAsync();

            return rows
                .OrderByDescending(x => x.MatchScore)
                .ThenByDescending(x => x.UpdatedAt ?? x.CreatedAt)
                .Take(limit)
                .Select(ToDto)
                .ToList();
        }

        private static PropertyCustomerMatchDto ToDto(
            PropertyCustomerMatch entity)
        {
            return new PropertyCustomerMatchDto
            {
                Id = entity.Id,
                PropertyId = entity.PropertyId,
                LeadId = entity.LeadId,
                MatchScore = entity.MatchScore,
                PriceMatched = entity.PriceMatched,
                LocationMatched = entity.LocationMatched,
                PropertyTypeMatched = entity.PropertyTypeMatched,
                RoomCountMatched = entity.RoomCountMatched,
                SizeMatched = entity.SizeMatched,
                MatchReason = entity.MatchReason,
                Status = entity.Status,
                CreatedAt = entity.CreatedAt,
                UpdatedAt = entity.UpdatedAt
            };
        }

        private static decimal NormalizeScore(decimal score)
        {
            if (score < 0)
                return 0;

            if (score > 100)
                return 100;

            return score;
        }

        private static int NormalizeLimit(int limit)
        {
            if (limit < 1)
                return 10;

            if (limit > 100)
                return 100;

            return limit;
        }
    }
}
