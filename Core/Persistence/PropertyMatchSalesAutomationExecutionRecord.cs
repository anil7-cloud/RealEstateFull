using System.ComponentModel.DataAnnotations;

namespace REAL_ESTATE_CLEAN.Core.Persistence;

public class PropertyMatchSalesAutomationExecutionRecord
{
    [Key]
    public Guid ExecutionId { get; set; }

    public int UserId { get; set; }

    public int MatchId { get; set; }

    public int LeadId { get; set; }

    public int PropertyId { get; set; }

    public string Status { get; set; } = "Pending";

    public string PayloadJson { get; set; } = "{}";

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    [ConcurrencyCheck]
    public long Version { get; set; }
}
