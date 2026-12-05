namespace REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

public static class PaymentCheckoutStates
{
    public const string Initializing = "Initializing";
    public const string Ready = "Ready";
    public const string ReviewRequired = "ReviewRequired";
    public const string Completed = "Completed";
    public const string Failed = "Failed";
    public const string Expired = "Expired";

    public static bool IsActive(string status)
    {
        return status is
            Initializing or Ready or ReviewRequired;
    }

    public static bool IsTerminal(string status)
    {
        return status is
            Completed or Failed or Expired;
    }

    public static bool IsValid(string status)
    {
        return IsActive(status) || IsTerminal(status);
    }

    public static bool CanTransition(
        string current,
        string next)
    {
        return (current, next) switch
        {
            (Initializing, Ready) => true,
            (Initializing, ReviewRequired) => true,
            (Ready, ReviewRequired) => true,
            (ReviewRequired, Completed) => true,
            (ReviewRequired, Failed) => true,
            (ReviewRequired, Expired) => true,
            _ => false
        };
    }
}
