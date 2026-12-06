using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;
using REAL_ESTATE_CLEAN.Core.Application.Services;

namespace REAL_ESTATE_CLEAN.Services.Ai;

public sealed class AutomationScheduledExecutionWorker
    : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AutomationScheduledExecutionWorker> _logger;

    public AutomationScheduledExecutionWorker(
        IServiceScopeFactory scopes,
        IConfiguration configuration,
        ILogger<AutomationScheduledExecutionWorker> logger)
    {
        _scopes = scopes;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        if (!_configuration.GetValue<bool>(
            "Automation:ScheduledExecutionEnabled"))
            return;

        using var timer = new PeriodicTimer(
            TimeSpan.FromMinutes(1));

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await ProcessAsync(stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    "Automation cycle failed: {ErrorType}",
                    ex.GetType().Name);
            }
        }
    }

    private async Task ProcessAsync(CancellationToken ct)
    {
        using var scanScope = _scopes.CreateScope();

        var db = scanScope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var records = await db
            .PropertyMatchSalesAutomationExecutions
            .AsNoTracking()
            .Where(x => x.Status == "Pending" ||
                        x.Status == "Approved")
            .OrderBy(x => x.UpdatedAt)
            .ToListAsync(ct);

        var processed = 0;

        foreach (var row in records)
        {
            ct.ThrowIfCancellationRequested();

            if (processed >= 25)
                break;

            try
            {
                var execution = JsonSerializer.Deserialize<
                    PropertyMatchSalesAutomationExecutionDto>(
                        row.PayloadJson);

                if (execution == null ||
                    execution.ExecutionId != row.ExecutionId ||
                    execution.MatchId != row.MatchId ||
                    execution.LeadId != row.LeadId ||
                    execution.PropertyId != row.PropertyId ||
                    execution.Status != row.Status ||
                    execution.ScheduledAt > DateTime.UtcNow)
                    continue;

                if (execution.RequiresApproval ||
                    !execution.AutoExecutable ||
                    execution.Action is not
                        ("FollowUp" or "SuggestAlternative"))
                    continue;

                using var scope = _scopes.CreateScope();

                var sp = scope.ServiceProvider;

                sp.GetRequiredService<AutomationBackgroundOwner>()
                    .Initialize(row.UserId);

                var store = sp.GetRequiredService<
                    PropertyCustomerMatchSalesAutomationExecutionStore>();

                var current = await store.GetAsync(row.ExecutionId);

                if (current == null ||
                    current.RequiresApproval ||
                    !current.AutoExecutable ||
                    current.Action != execution.Action)
                    continue;

                var decision = await sp.GetRequiredService<
                    PropertyCustomerMatchSalesAutomationDecisionService>()
                    .GetForMatchAsync(row.MatchId);

                if (decision == null ||
                    decision.MatchId != row.MatchId ||
                    decision.LeadId != row.LeadId ||
                    decision.PropertyId != row.PropertyId ||
                    decision.RecommendedAction != current.Action ||
                    decision.Decision != "AutoExecute" ||
                    !decision.CanAutoExecute ||
                    decision.RequiresHumanApproval)
                    continue;

                processed++;

                await store.ExecuteForVerifiedOwnerAsync(
                    row.ExecutionId,
                    row.UserId,
                    sp.GetRequiredService<LeadTaskService>());
            }
            catch (OperationCanceledException)
                when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    "Automation execution skipped: {Id}, {ErrorType}",
                    row.ExecutionId,
                    ex.GetType().Name);
            }
        }
    }
}
