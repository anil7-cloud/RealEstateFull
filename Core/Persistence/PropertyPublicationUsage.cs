using Microsoft.EntityFrameworkCore;

namespace REAL_ESTATE_CLEAN.Core.Persistence;

[Index(nameof(UserId), nameof(CreatedAt))]
public class PropertyPublicationUsage
{
    public long Id { get; set; }

    public int UserId { get; set; }

    public int PropertyId { get; set; }

    public string PlanCode { get; set; } = "Free";

    public DateTime CreatedAt { get; set; }
        = DateTime.UtcNow;
}
