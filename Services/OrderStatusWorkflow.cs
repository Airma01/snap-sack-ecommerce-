namespace snap_sack_ecommerce_.Services;

public static class OrderStatusWorkflow
{
    private static readonly IReadOnlyDictionary<string, string[]> Transitions =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Pending"] = ["Confirmed", "Cancelled"],
            ["Confirmed"] = ["Processing", "Cancelled"],
            ["Processing"] = ["Shipped", "Cancelled"],
            ["Shipped"] = ["Delivered"],
            ["Delivered"] = [],
            ["Cancelled"] = []
        };

    public static IReadOnlyList<string> Next(string? current) =>
        current is not null && Transitions.TryGetValue(current, out var next) ? next : [];

    public static bool CanTransition(string? current, string? next) =>
        next is not null && Next(current).Contains(next, StringComparer.OrdinalIgnoreCase);
}
