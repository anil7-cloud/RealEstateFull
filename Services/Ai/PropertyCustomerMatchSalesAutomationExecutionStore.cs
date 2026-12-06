using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;
using REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

namespace REAL_ESTATE_CLEAN.Services.Ai;

public sealed class PropertyCustomerMatchSalesAutomationExecutionStore
{
    private readonly AppDbContext _db;
    private readonly AutomationBackgroundOwner? _backgroundOwner;

    private readonly IHttpContextAccessor _http;
    private readonly FeatureAccessService _features;

    public PropertyCustomerMatchSalesAutomationExecutionStore(
        AppDbContext db,
        IHttpContextAccessor http,
        FeatureAccessService features,
        AutomationBackgroundOwner? backgroundOwner = null)
    {
        _db = db;
        _http = http;
        _features = features;
        _backgroundOwner = backgroundOwner;
    }


    internal async Task<PropertyMatchSalesAutomationExecutionDto?>
        ExecuteCrmTaskAsync(
            Guid executionId,
            REAL_ESTATE_CLEAN.Core.Application.Services
                .LeadTaskService taskService)
    {
        var userId = await RequireUserAsync();

        return await ExecuteForVerifiedOwnerAsync(
            executionId, userId, taskService);
    }

    internal async Task<PropertyMatchSalesAutomationExecutionDto?>
        ExecuteForVerifiedOwnerAsync(
            Guid executionId,
            int userId,
            REAL_ESTATE_CLEAN.Core.Application.Services
                .LeadTaskService taskService)
    {
        if (userId <= 0 ||
            !await _features.CanAccessAsync(
                userId, PackageFeature.SalesAutomation))
            throw new UnauthorizedAccessException();

        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        try
        {
            var record = await OwnedRecords(userId)
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.ExecutionId == executionId);

            if (record == null)
                return null;

            var execution = JsonSerializer.Deserialize<
                PropertyMatchSalesAutomationExecutionDto>(
                    record.PayloadJson)
                ?? throw new InvalidOperationException(
                    "Invalid execution payload.");

            if (execution.Status == "Completed")
                return execution;

            if (execution.Status != "Pending" &&
                execution.Status != "Approved")
                return null;

            if (execution.ScheduledAt > DateTime.UtcNow)
                return null;

            var taskType = execution.Action switch
            {
                "FollowUp" => "FollowUp",
                "Call" => "Call",
                "SuggestAlternative" => "FollowUp",
                "ScheduleMeeting" => "Meeting",
                "SendOffer" => "Offer",
                _ => null
            };

            if (taskType == null)
                return null;

            var requiresApproval =
                execution.RequiresApproval ||
                !execution.AutoExecutable ||
                (execution.Action != "FollowUp" &&
                 execution.Action != "SuggestAlternative");

            if (requiresApproval &&
                (execution.Status != "Approved" ||
                 !execution.ApprovedAt.HasValue ||
                 execution.ApprovedBy != $"User:{userId}"))
                return null;

            var now = DateTime.UtcNow;

            if (_http.HttpContext == null)
            {
                if (_backgroundOwner?.UserId != userId ||
                    execution.RequiresApproval ||
                    !execution.AutoExecutable ||
                    execution.Action is not
                        ("FollowUp" or "SuggestAlternative"))
                {
                    return execution;
                }
            }

            var claimed = await OwnedRecords(userId)
                .Where(x =>
                    x.ExecutionId == executionId &&
                    x.Version == record.Version &&
                    x.Status == record.Status)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.Status, "Executing")
                    .SetProperty(x => x.Version, x => x.Version + 1)
                    .SetProperty(x => x.UpdatedAt, now));

            if (claimed != 1)
                throw new DbUpdateConcurrencyException(
                    "Execution already claimed.");

            var task = await taskService.CreateForVerifiedOwnerAsync(
                new LeadTask
                {
                    LeadId = record.LeadId,
                    PropertyId = record.PropertyId,

                    Title = string.IsNullOrWhiteSpace(
                        execution.ActionTitle)
                            ? execution.Action
                            : execution.ActionTitle,

                    Description =
                        execution.Instruction +
                        Environment.NewLine +
                        execution.Reason,

                    TaskType = taskType,

                    Priority = execution.Urgency switch
                    {
                        "Critical" => "Urgent",
                        "High" => "High",
                        "Low" => "Low",
                        _ => "Normal"
                    },

                    DueDate = now
                }, userId);

            execution.Status = "Completed";
            execution.StartedAt = now;
            execution.CompletedAt = DateTime.UtcNow;
            execution.UpdatedAt = DateTime.UtcNow;
            execution.AttemptCount++;
            execution.LastError = string.Empty;
            execution.Result = $"CRM task created: {task.Id}";

            var payload = JsonSerializer.Serialize(execution);

            var completed = await OwnedRecords(userId)
                .Where(x =>
                    x.ExecutionId == executionId &&
                    x.Version == record.Version + 1 &&
                    x.Status == "Executing")
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.Status, "Completed")
                    .SetProperty(x => x.PayloadJson, payload)
                    .SetProperty(x => x.Version, x => x.Version + 1)
                    .SetProperty(x => x.UpdatedAt,
                        execution.UpdatedAt));

            if (completed != 1)
                throw new DbUpdateConcurrencyException(
                    "Execution completion conflict.");

            await transaction.CommitAsync();

            return execution;
        }
        catch
        {
            await transaction.RollbackAsync();
            _db.ChangeTracker.Clear();
            throw;
        }
    }

    internal async Task<string> GetVerifiedActorAsync()
    {
        var userId = await RequireUserAsync();
        return $"User:{userId}";
    }

    private async Task<int> RequireUserAsync(bool allowBackground = false)
    {
        if (allowBackground &&
            _http.HttpContext == null &&
            _backgroundOwner?.UserId is int ownerId)
        {
            if (!await _features.CanAccessAsync(
                ownerId, PackageFeature.SalesAutomation))
                throw new UnauthorizedAccessException();

            return ownerId;
        }

        var principal = _http.HttpContext?.User;

        if (principal?.Identity?.IsAuthenticated != true ||
            !int.TryParse(
                principal.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                out var userId) ||
            userId <= 0)
        {
            throw new UnauthorizedAccessException();
        }

        if (!await _features.CanAccessAsync(
            userId, PackageFeature.SalesAutomation))
        {
            throw new UnauthorizedAccessException();
        }

        return userId;
    }

    private IQueryable<PropertyMatchSalesAutomationExecutionRecord>
        OwnedRecords(int userId)
    {
        return _db.PropertyMatchSalesAutomationExecutions
            .Where(x => x.UserId == userId &&
                _db.Properties.Any(p =>
                    p.Id == x.PropertyId &&
                    p.AppUserId == userId &&
                    p.IsActive) &&
                _db.Set<PropertyCustomerMatch>().Any(m =>
                    m.Id == x.MatchId &&
                    m.PropertyId == x.PropertyId &&
                    m.LeadId == x.LeadId) &&
                _db.Leads.Any(l =>
                    l.Id == x.LeadId &&
                    l.AppUserId == userId));
    }

    public async Task<
        List<PropertyMatchSalesAutomationExecutionDto>>
        GetAllAsync()
    {
        var userId = await RequireUserAsync(allowBackground: true);

        var rows = await OwnedRecords(userId)
            .AsNoTracking()
            .ToListAsync();

        return rows.Select(x =>
            JsonSerializer.Deserialize<
                PropertyMatchSalesAutomationExecutionDto>(
                    x.PayloadJson)!)
            .OrderByDescending(x => x.ExecutionScore)
            .ThenBy(x => x.ScheduledAt)
            .ToList();
    }

    public async Task<
        PropertyMatchSalesAutomationExecutionDto?>
        GetAsync(Guid executionId)
    {
        var userId = await RequireUserAsync(allowBackground: true);

        var row = await OwnedRecords(userId)
            .AsNoTracking()
            .SingleOrDefaultAsync(x =>
                x.ExecutionId == executionId);

        return row == null ? null :
            JsonSerializer.Deserialize<
                PropertyMatchSalesAutomationExecutionDto>(
                    row.PayloadJson);
    }

    internal async Task<
        PropertyMatchSalesAutomationExecutionDto>
        CreateAsync(
            PropertyMatchSalesAutomationExecutionDto execution)
    {
        var userId = await RequireUserAsync();

        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        var ownsMatch = await (
            from m in _db.Set<PropertyCustomerMatch>()
            join p in _db.Properties
                on m.PropertyId equals p.Id
            join l in _db.Leads
                on m.LeadId equals l.Id
            where m.Id == execution.MatchId &&
                m.PropertyId == execution.PropertyId &&
                m.LeadId == execution.LeadId &&
                p.AppUserId == userId &&
                l.AppUserId == userId &&
                p.IsActive
            select m.Id
        ).AnyAsync();

        if (!ownsMatch)
            throw new UnauthorizedAccessException();

        var existing = await OwnedRecords(userId)
            .AsNoTracking()
            .Where(x => x.MatchId == execution.MatchId &&
                x.Status != "Cancelled")
            .ToListAsync();

        foreach (var row in existing)
        {
            var item = JsonSerializer.Deserialize<
                PropertyMatchSalesAutomationExecutionDto>(
                    row.PayloadJson);

            if (item != null &&
                item.Action == execution.Action)
            {
                await transaction.CommitAsync();
                return item;
            }
        }

        execution.ExecutionId = Guid.NewGuid();
        execution.CreatedAt = DateTime.UtcNow;
        execution.UpdatedAt = execution.CreatedAt;

        var record =
            new PropertyMatchSalesAutomationExecutionRecord
            {
                ExecutionId = execution.ExecutionId,
                UserId = userId,
                MatchId = execution.MatchId,
                LeadId = execution.LeadId,
                PropertyId = execution.PropertyId,
                Status = execution.Status,
                PayloadJson =
                    JsonSerializer.Serialize(execution),
                CreatedAt = execution.CreatedAt,
                UpdatedAt = execution.UpdatedAt,
                Version = 1
            };

        _db.PropertyMatchSalesAutomationExecutions.Add(record);

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return execution;
    }

    internal async Task<
        PropertyMatchSalesAutomationExecutionDto?>
        UpdateAsync(
            Guid executionId,
            Func<PropertyMatchSalesAutomationExecutionDto, bool>
                transition)
    {
        var userId = await RequireUserAsync();

        var row = await OwnedRecords(userId)
            .AsNoTracking()
            .SingleOrDefaultAsync(x =>
                x.ExecutionId == executionId);

        if (row == null)
            return null;

        var execution = JsonSerializer.Deserialize<
            PropertyMatchSalesAutomationExecutionDto>(
                row.PayloadJson)!;

        if (!transition(execution))
            return execution;

        execution.UpdatedAt = DateTime.UtcNow;

        var payload = JsonSerializer.Serialize(execution);
        var status = execution.Status;
        var updatedAt = execution.UpdatedAt;
        var version = row.Version;

        var affected = await OwnedRecords(userId)
            .Where(x =>
                x.ExecutionId == executionId &&
                x.Version == version)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Status, status)
                .SetProperty(x => x.PayloadJson, payload)
                .SetProperty(x => x.UpdatedAt, updatedAt)
                .SetProperty(x => x.Version, x => x.Version + 1));

        if (affected != 1)
            throw new DbUpdateConcurrencyException(
                "Automation execution changed concurrently.");

        return execution;
    }
}
