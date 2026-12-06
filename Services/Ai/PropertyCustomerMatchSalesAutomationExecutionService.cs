using Microsoft.EntityFrameworkCore;

namespace REAL_ESTATE_CLEAN.Services.Ai
{
    public class PropertyCustomerMatchSalesAutomationExecutionService
    {
        private readonly
            PropertyCustomerMatchSalesAutomationService
                _automationService;

        private readonly
            PropertyCustomerMatchSalesAutomationExecutionStore
                _store;


        private readonly
            REAL_ESTATE_CLEAN.Core.Application.Services
                .LeadTaskService _taskService;


        internal Task<PropertyMatchSalesAutomationExecutionDto?>
            RequireHumanApprovalAsync(Guid executionId)
        {
            return _store.UpdateAsync(executionId, execution =>
            {
                if (execution.Status != "Pending" &&
                    execution.Status != "Approved")
                    return false;

                if (execution.RequiresApproval &&
                    !execution.AutoExecutable &&
                    execution.Status == "Approved" &&
                    execution.ApprovedAt.HasValue &&
                    !string.IsNullOrWhiteSpace(execution.ApprovedBy))
                    return false;

                execution.RequiresApproval = true;
                execution.AutoExecutable = false;
                execution.Status = "Pending";
                execution.ApprovedBy = string.Empty;
                execution.ApprovedAt = null;

                return true;
            });
        }

        internal Task<PropertyMatchSalesAutomationExecutionDto?>
            ExecuteCrmTaskAsync(Guid executionId)
        {
            return _store.ExecuteCrmTaskAsync(
                executionId, _taskService);
        }

        public PropertyCustomerMatchSalesAutomationExecutionService(
            PropertyCustomerMatchSalesAutomationService
                automationService,
            PropertyCustomerMatchSalesAutomationExecutionStore store,
            REAL_ESTATE_CLEAN.Core.Application.Services
                .LeadTaskService taskService)
        {
            _automationService = automationService;
            _store = store;
            _taskService = taskService;
        }

        public async Task<
            List<PropertyMatchSalesAutomationExecutionDto>>
            CreatePendingExecutionsAsync(
                int limit = 50)
        {

            var automations = await _automationService
                .GetAutomationsAsync(NormalizeLimit(limit));

            var result =
                new List<PropertyMatchSalesAutomationExecutionDto>();

            foreach (var automation in automations)
            {
                result.Add(await _store.CreateAsync(
                    CreateExecution(automation)));
            }

            return result
                .OrderByDescending(x => x.ExecutionScore)
                .ThenBy(x => x.ScheduledAt)
                .ToList();
        }

        public Task<
            List<PropertyMatchSalesAutomationExecutionDto>>
            GetExecutionsAsync()
        {

            return _store.GetAllAsync();
        }

        public Task<
            PropertyMatchSalesAutomationExecutionDto?>
            GetExecutionAsync(
                Guid executionId)
        {

            return _store.GetAsync(executionId);
        }

        public async Task<
            PropertyMatchSalesAutomationExecutionDto?>
            CreateForMatchAsync(
                int matchId)
        {

            if (matchId <= 0)
                throw new ArgumentOutOfRangeException(nameof(matchId));

            var automation = await _automationService
                .GetForMatchAsync(matchId);

            if (automation == null)
                return null;

            return await _store.CreateAsync(
                CreateExecution(automation));
        }

        public async Task<
            PropertyMatchSalesAutomationExecutionDto?>
            ApproveAsync(
                Guid executionId,
                string approvedBy = "System")
        {

            var verifiedActor = await _store.GetVerifiedActorAsync();

            return await _store.UpdateAsync(executionId, execution =>
            {
                if (execution.Status != "Pending")
                    return false;

                if (string.IsNullOrWhiteSpace(approvedBy) ||
                    approvedBy == "System" ||
                    approvedBy == "AutomationOrchestrator")
                    return false;

                execution.Status = "Approved";
                execution.ApprovedBy = verifiedActor;
                execution.ApprovedAt = DateTime.UtcNow;

                return true;
            });
        }

        public Task<
            PropertyMatchSalesAutomationExecutionDto?>
            StartAsync(
                Guid executionId)
        {
            throw new InvalidOperationException(
                "Legacy execution transition disabled. "
                + "Use the transactional action handler.");
        }

        public Task<
            PropertyMatchSalesAutomationExecutionDto?>
            CompleteAsync(
                Guid executionId,
                string result = "")
        {
            throw new InvalidOperationException(
                "Legacy execution transition disabled. "
                + "Use the transactional action handler.");
        }

        public Task<
            PropertyMatchSalesAutomationExecutionDto?>
            FailAsync(
                Guid executionId,
                string error)
        {
            throw new InvalidOperationException(
                "Legacy execution transition disabled. "
                + "Use the transactional action handler.");
        }

        public Task<
            PropertyMatchSalesAutomationExecutionDto?>
            CancelAsync(
                Guid executionId,
                string reason = "")
        {

            return _store.UpdateAsync(executionId, execution =>
            {
                if (execution.Status != "Pending" &&
                    execution.Status != "Approved" &&
                    execution.Status != "Failed")
                    return false;

                execution.Status = "Cancelled";
                execution.Result = reason;
                execution.CancelledAt = DateTime.UtcNow;

                return true;
            });
        }

        public Task<
            PropertyMatchSalesAutomationExecutionDto?>
            RetryAsync(
                Guid executionId)
        {

            return _store.UpdateAsync(executionId, execution =>
            {
                if (execution.Status != "Failed")
                    return false;

                execution.Status =
                    execution.ApprovedAt.HasValue &&
                    !string.IsNullOrWhiteSpace(execution.ApprovedBy)
                        ? "Approved"
                        : "Pending";

                execution.LastError = string.Empty;
                execution.FailedAt = null;
                execution.StartedAt = null;

                return true;
            });
        }

        public async Task<
            List<PropertyMatchSalesAutomationExecutionDto>>
            GetPendingAsync()
        {
            var executions =
                await GetExecutionsAsync();

            return executions
                .Where(x =>
                    x.Status == "Pending")
                .OrderByDescending(
                    x => x.ExecutionScore)
                .ToList();
        }

        public async Task<
            List<PropertyMatchSalesAutomationExecutionDto>>
            GetApprovedAsync()
        {
            var executions =
                await GetExecutionsAsync();

            return executions
                .Where(x =>
                    x.Status == "Approved")
                .OrderByDescending(
                    x => x.ExecutionScore)
                .ToList();
        }

        public async Task<
            List<PropertyMatchSalesAutomationExecutionDto>>
            GetFailedAsync()
        {
            var executions =
                await GetExecutionsAsync();

            return executions
                .Where(x =>
                    x.Status == "Failed")
                .OrderByDescending(
                    x => x.UpdatedAt)
                .ToList();
        }

        public async Task<
            PropertyMatchSalesAutomationExecutionSummaryDto>
            GetSummaryAsync()
        {
            var executions =
                await GetExecutionsAsync();

            if (executions.Count == 0)
            {
                return new
                    PropertyMatchSalesAutomationExecutionSummaryDto
                {
                    GeneratedAt =
                        DateTime.UtcNow
                };
            }

            return new
                PropertyMatchSalesAutomationExecutionSummaryDto
            {
                TotalExecutions =
                    executions.Count,

                PendingExecutions =
                    executions.Count(
                        x => x.Status == "Pending"),

                ApprovedExecutions =
                    executions.Count(
                        x => x.Status == "Approved"),

                ExecutingExecutions =
                    executions.Count(
                        x => x.Status == "Executing"),

                CompletedExecutions =
                    executions.Count(
                        x => x.Status == "Completed"),

                FailedExecutions =
                    executions.Count(
                        x => x.Status == "Failed"),

                CancelledExecutions =
                    executions.Count(
                        x => x.Status == "Cancelled"),

                ApprovalRequired =
                    executions.Count(
                        x =>
                            x.RequiresApproval &&
                            x.Status == "Pending"),

                AverageExecutionScore =
                    Math.Round(
                        executions.Average(
                            x => x.ExecutionScore),
                        2),

                TotalAttempts =
                    executions.Sum(
                        x => x.AttemptCount),

                GeneratedAt =
                    DateTime.UtcNow
            };
        }

        private static
            PropertyMatchSalesAutomationExecutionDto
            CreateExecution(
                PropertyMatchSalesAutomationDto automation)
        {
            return new
                PropertyMatchSalesAutomationExecutionDto
            {
                ExecutionId =
                    Guid.NewGuid(),

                MatchId =
                    automation.MatchId,

                LeadId =
                    automation.LeadId,

                PropertyId =
                    automation.PropertyId,

                AutomationType =
                    automation.AutomationType,

                Action =
                    automation.Action,

                ActionTitle =
                    automation.ActionTitle,

                Channel =
                    automation.Channel,

                Status = "Pending",

                ExecutionScore =
                    automation.AutomationScore,

                Urgency =
                    automation.Urgency,

                UrgencyScore =
                    automation.UrgencyScore,

                RequiresApproval =
                    automation.RequiresApproval ||
                    !automation.AutoExecutable,

                AutoExecutable =
                    automation.AutoExecutable,

                ScheduledAt =
                    automation.ExecuteAt,

                Instruction =
                    automation.Instruction,

                Reason =
                    automation.Reason,

                CreatedAt =
                    DateTime.UtcNow,

                UpdatedAt =
                    DateTime.UtcNow
            };
        }

        private static int NormalizeLimit(
            int limit)
        {
            if (limit < 1)
                return 10;

            return Math.Min(
                limit,
                100);
        }
    }

    public class PropertyMatchSalesAutomationExecutionDto
    {
        public Guid ExecutionId { get; set; }

        public int MatchId { get; set; }

        public int LeadId { get; set; }

        public int PropertyId { get; set; }

        public string AutomationType { get; set; }
            = string.Empty;

        public string Action { get; set; }
            = string.Empty;

        public string ActionTitle { get; set; }
            = string.Empty;

        public string Channel { get; set; }
            = string.Empty;

        public string Status { get; set; }
            = "Pending";

        public decimal ExecutionScore { get; set; }

        public string Urgency { get; set; }
            = string.Empty;

        public decimal UrgencyScore { get; set; }

        public bool RequiresApproval { get; set; }

        public bool AutoExecutable { get; set; }

        public DateTime ScheduledAt { get; set; }

        public string Instruction { get; set; }
            = string.Empty;

        public string Reason { get; set; }
            = string.Empty;

        public string ApprovedBy { get; set; }
            = string.Empty;

        public string Result { get; set; }
            = string.Empty;

        public string LastError { get; set; }
            = string.Empty;

        public int AttemptCount { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime UpdatedAt { get; set; }

        public DateTime? ApprovedAt { get; set; }

        public DateTime? StartedAt { get; set; }

        public DateTime? CompletedAt { get; set; }

        public DateTime? FailedAt { get; set; }

        public DateTime? CancelledAt { get; set; }
    }

    public class PropertyMatchSalesAutomationExecutionSummaryDto
    {
        public int TotalExecutions { get; set; }

        public int PendingExecutions { get; set; }

        public int ApprovedExecutions { get; set; }

        public int ExecutingExecutions { get; set; }

        public int CompletedExecutions { get; set; }

        public int FailedExecutions { get; set; }

        public int CancelledExecutions { get; set; }

        public int ApprovalRequired { get; set; }

        public decimal AverageExecutionScore { get; set; }

        public int TotalAttempts { get; set; }

        public DateTime GeneratedAt { get; set; }
    }
}
