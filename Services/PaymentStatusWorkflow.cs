namespace snap_sack_ecommerce_.Services;

public static class PaymentStatusWorkflow
{
    private static readonly IReadOnlyDictionary<string, string[]> Transitions =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Pending"] = ["Paid", "Failed"],
            ["Failed"] = ["Pending", "Paid"],
            ["Paid"] = ["Refunded"],
            ["Refunded"] = []
        };

    public static IReadOnlyList<string> Next(string? current, string? paymentMethod = null) =>
        current is not null && Transitions.TryGetValue(current, out var next)
            ? next.Where(status => status != "Paid" || AllowsManualPaidVerification(paymentMethod)).ToArray()
            : [];

    public static bool CanTransition(string? current, string? next, string? paymentMethod = null) =>
        next is not null && Next(current, paymentMethod).Contains(next, StringComparer.OrdinalIgnoreCase);

    public static bool AllowsManualPaidVerification(string? paymentMethod) =>
        paymentMethod is not null && new[] { "bank transfer", "manual bank transfer", "cash", "cash on delivery" }
            .Contains(paymentMethod.Trim(), StringComparer.OrdinalIgnoreCase);
}
