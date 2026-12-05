namespace REAL_ESTATE_CLEAN.Core.Persistence;

public class Lead
{
    public int Id { get; set; }

    public int? AppUserId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
