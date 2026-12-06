namespace REAL_ESTATE_CLEAN.Services.Ai;

public sealed class AutomationBackgroundOwner
{
    internal int? UserId { get; private set; }

    internal void Initialize(int userId)
    {
        if (userId <= 0 || UserId.HasValue)
            throw new UnauthorizedAccessException();

        UserId = userId;
    }
}
