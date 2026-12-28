namespace snap_sack_ecommerce_.ViewModels.Admin;

public sealed class DashboardViewModel
{
    public int TotalProducts { get; init; }
    public int TotalCustomers { get; init; }
    public int TotalOrders { get; init; }
    public decimal PaidRevenue { get; init; }
    public int PendingOrders { get; init; }
    public int DeliveredOrders { get; init; }
    public int LowStockProducts { get; init; }
    public int NewCustomers { get; init; }
    public IReadOnlyList<DashboardOrderRow> RecentOrders { get; init; } = [];
    public IReadOnlyList<BestSellingProductRow> BestSellingProducts { get; init; } = [];
    public IReadOnlyList<SalesChartPoint> Sales { get; init; } = [];
    public IReadOnlyList<OrderStatusChartPoint> OrderStatuses { get; init; } = [];
    public IReadOnlyList<CategoryPerformancePoint> CategoryPerformance { get; init; } = [];
    public IReadOnlyList<RecentActivityRow> RecentActivity { get; init; } = [];
    public string SelectedPeriod { get; init; } = "daily";
    public DateTime? From { get; init; }
    public DateTime? To { get; init; }
}

public sealed record DashboardOrderRow(
    int OrderId, string CustomerName, DateTime OrderDate, decimal TotalAmount, string OrderStatus, string PaymentStatus);

public sealed record BestSellingProductRow(int ProductId, string Name, string? ImageUrl, int UnitsSold);

public sealed record SalesChartPoint(DateTime Date, decimal Amount);

public sealed record OrderStatusChartPoint(string Status, int Count);

public sealed record CategoryPerformancePoint(string Name, int ProductCount, int UnitsSold);

public sealed record RecentActivityRow(string Title, string Activity, DateTime OccurredAt, string? Detail);

public sealed record DailyPaidSalesRow(DateTime Date, decimal Amount);
