namespace REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

public sealed record SubscriptionPlan(
    string Code,
    string Name,
    decimal MonthlyPrice,
    int? PropertyLimit,
    int? CustomerLimit,
    bool Messaging,
    bool AdvancedCrm,
    bool AdvancedSearch,
    bool AiMatching,
    bool SalesAutomation,
    bool VirtualTour,
    bool AdvancedAi
);

public static class SubscriptionPlans
{
    public static IReadOnlyList<SubscriptionPlan> All { get; } =
        Array.AsReadOnly(new SubscriptionPlan[]
        {
            new(
                "Free",
                "Ücretsiz",
                0m,
            1,
                10,
                true,
                false,
                false,
                false,
                false,
                false,
                false
            ),

            new(
                "Standard",
                "Standart",
                4000m,
            5,
                100,
                true,
                true,
                true,
                false,
                false,
                false,
                false
            ),

            new(
                "Medium",
                "Medium",
                6000m,
            8,
                500,
                true,
                true,
                true,
                true,
                true,
                false,
                false
            ),

            new(
                "Premium",
                "Premium",
                7000m,
            null,
                null,
                true,
                true,
                true,
                true,
                true,
                true,
                true
            )
        });

    public static SubscriptionPlan? Find(string? code)
    {
        return All.FirstOrDefault(x =>
            string.Equals(
                x.Code,
                code,
                StringComparison.OrdinalIgnoreCase
            ));
    }

    public static SubscriptionPlan Free =>
        All.First(x => x.Code == "Free");
}
