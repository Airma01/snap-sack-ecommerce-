using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using snap_sack_ecommerce_.Data;
using snap_sack_ecommerce_.ViewModels.Admin;

namespace snap_sack_ecommerce_.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public sealed class DashboardController(AppDbContext dbContext) : Controller
{
    private const int LowStockThreshold = 5;

    [HttpGet]
    public async Task<IActionResult> Index(
        string? period,
        DateTime? from,
        DateTime? to,
        CancellationToken cancellationToken)
    {
        period = NormalizePeriod(period);
        var today = DateTime.UtcNow.Date;
        var (rangeStart, rangeEnd, bucket) = GetRange(period, today);

        if (from.HasValue && to.HasValue && from.Value.Date <= to.Value.Date)
        {
            rangeStart = DateTime.SpecifyKind(from.Value.Date, DateTimeKind.Utc);
            rangeEnd = DateTime.SpecifyKind(to.Value.Date.AddDays(1), DateTimeKind.Utc);
            if (rangeEnd - rangeStart > TimeSpan.FromDays(366)) rangeEnd = rangeStart.AddDays(366);
            bucket = rangeEnd - rangeStart <= TimeSpan.FromDays(45) ? "day"
                : rangeEnd - rangeStart <= TimeSpan.FromDays(140) ? "week" : "month";
        }

        var last30Days = today.AddDays(-29);
        var totalProducts = await dbContext.Products.AsNoTracking().CountAsync(cancellationToken);
        var totalCustomers = await dbContext.ApplicationUsers.AsNoTracking()
            .CountAsync(user => user.Role == "Customer", cancellationToken);
        var newCustomers = await dbContext.ApplicationUsers.AsNoTracking()
            .CountAsync(user => user.Role == "Customer" && user.CreatedAt >= last30Days, cancellationToken);
        var totalOrders = await dbContext.Orders.AsNoTracking().CountAsync(cancellationToken);
        var pendingOrders = await dbContext.Orders.AsNoTracking()
            .CountAsync(order => order.Status.ToLower() == "pending", cancellationToken);
        var deliveredOrders = await dbContext.Orders.AsNoTracking()
            .CountAsync(order => order.Status.ToLower() == "delivered", cancellationToken);
        var lowStockProducts = await dbContext.Products.AsNoTracking()
            .CountAsync(product => product.IsAvailable && product.StockQuantity <= LowStockThreshold, cancellationToken);
        var paidRevenue = await dbContext.Payments.AsNoTracking()
            .Where(payment => payment.PaymentStatus.ToLower() == "paid")
            .Select(payment => (decimal?)payment.Amount)
            .SumAsync(cancellationToken) ?? 0m;

        var orderStatusCounts = await dbContext.Orders.AsNoTracking()
            .GroupBy(order => order.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);
        var statusCounts = orderStatusCounts.ToDictionary(
            item => item.Status,
            item => item.Count,
            StringComparer.OrdinalIgnoreCase);
        var orderStatuses = new[] { "Pending", "Confirmed", "Processing", "Shipped", "Delivered", "Cancelled" }
            .Select(status => new OrderStatusChartPoint(status, statusCounts.GetValueOrDefault(status)))
            .ToList();

        var salesByDay = await dbContext.Payments.AsNoTracking()
            .Where(payment => payment.PaymentStatus.ToLower() == "paid"
                && payment.PaymentDate.HasValue
                && payment.PaymentDate >= rangeStart
                && payment.PaymentDate < rangeEnd)
            .GroupBy(payment => payment.PaymentDate!.Value.Date)
            .Select(group => new DailyPaidSalesRow(group.Key, group.Sum(payment => payment.Amount)))
            .ToListAsync(cancellationToken);
        var sales = BuildSalesBuckets(salesByDay, rangeStart, rangeEnd, bucket);

        var recentOrders = await dbContext.Orders.AsNoTracking()
            .OrderByDescending(order => order.OrderDate)
            .Take(6)
            .Select(order => new DashboardOrderRow(order.OrderId,
                order.ApplicationUser!.FirstName + " " + order.ApplicationUser.LastName,
                order.OrderDate, order.TotalAmount, order.Status,
                order.Payment == null ? "Unpaid" : order.Payment.PaymentStatus))
            .ToListAsync(cancellationToken);

        var bestSellingRows = await (
            from item in dbContext.OrderItems.AsNoTracking()
            join order in dbContext.Orders.AsNoTracking() on item.OrderId equals order.OrderId
            join payment in dbContext.Payments.AsNoTracking() on order.OrderId equals payment.OrderId
            join product in dbContext.Products.AsNoTracking() on item.ProductId equals product.ProductId
            where payment.PaymentStatus.ToLower() == "paid"
            group item by new { item.ProductId, product.Name, product.ImageUrl } into grouped
            orderby grouped.Sum(item => item.Quantity) descending
            select new
            {
                grouped.Key.ProductId,
                grouped.Key.Name,
                grouped.Key.ImageUrl,
                UnitsSold = grouped.Sum(item => item.Quantity)
            })
            .Take(5)
            .ToListAsync(cancellationToken);
        var bestSelling = bestSellingRows
            .Select(item => new BestSellingProductRow(item.ProductId, item.Name, item.ImageUrl, item.UnitsSold))
            .ToList();

        var categoryProducts = await dbContext.Categories.AsNoTracking()
            .Select(category => new
            {
                category.CategoryId,
                category.Name,
                ProductCount = category.Products.Count
            })
            .ToListAsync(cancellationToken);
        var paidUnitsByCategory = await (
            from item in dbContext.OrderItems.AsNoTracking()
            join order in dbContext.Orders.AsNoTracking() on item.OrderId equals order.OrderId
            join payment in dbContext.Payments.AsNoTracking() on order.OrderId equals payment.OrderId
            join product in dbContext.Products.AsNoTracking() on item.ProductId equals product.ProductId
            where payment.PaymentStatus.ToLower() == "paid"
            group item by product.CategoryId into grouped
            select new { CategoryId = grouped.Key, UnitsSold = grouped.Sum(item => item.Quantity) })
            .ToListAsync(cancellationToken);
        var paidUnitsLookup = paidUnitsByCategory.ToDictionary(item => item.CategoryId, item => item.UnitsSold);
        var categoryDistribution = categoryProducts
            .Select(category => new CategoryPerformancePoint(
                category.Name,
                category.ProductCount,
                paidUnitsLookup.GetValueOrDefault(category.CategoryId)))
            .OrderByDescending(category => category.UnitsSold)
            .ThenBy(category => category.Name)
            .Take(8)
            .ToList();

        var recentCustomers = await dbContext.ApplicationUsers.AsNoTracking()
            .Where(user => user.Role == "Customer")
            .OrderByDescending(user => user.CreatedAt)
            .Take(5)
            .Select(user => new RecentActivityRow(
                user.FirstName + " " + user.LastName,
                "Customer joined",
                user.CreatedAt,
                null))
            .ToListAsync(cancellationToken);
        var recentProducts = await dbContext.Products.AsNoTracking()
            .OrderByDescending(product => product.CreatedAt)
            .Take(5)
            .Select(product => new RecentActivityRow(product.Name, "Product added", product.CreatedAt, null))
            .ToListAsync(cancellationToken);
        var recentActivity = recentCustomers.Concat(recentProducts)
            .OrderByDescending(item => item.OccurredAt)
            .Take(8)
            .ToList();

        return View(new DashboardViewModel
        {
            TotalProducts = totalProducts,
            TotalCustomers = totalCustomers,
            TotalOrders = totalOrders,
            PaidRevenue = paidRevenue,
            PendingOrders = pendingOrders,
            DeliveredOrders = deliveredOrders,
            LowStockProducts = lowStockProducts,
            NewCustomers = newCustomers,
            RecentOrders = recentOrders,
            BestSellingProducts = bestSelling,
            Sales = sales,
            OrderStatuses = orderStatuses,
            CategoryPerformance = categoryDistribution,
            RecentActivity = recentActivity,
            SelectedPeriod = period,
            From = from,
            To = to
        });
    }

    private static string NormalizePeriod(string? period) => period?.Trim().ToLowerInvariant() switch
    {
        "weekly" => "weekly",
        "monthly" => "monthly",
        "yearly" => "yearly",
        _ => "daily"
    };

    private static (DateTime Start, DateTime End, string Bucket) GetRange(string period, DateTime today) => period switch
    {
        "weekly" => (today.AddDays(-83), today.AddDays(1), "week"),
        "monthly" => (new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-11), today.AddDays(1), "month"),
        "yearly" => (new DateTime(today.Year - 4, 1, 1, 0, 0, 0, DateTimeKind.Utc), today.AddDays(1), "year"),
        _ => (today.AddDays(-13), today.AddDays(1), "day")
    };

    private static IReadOnlyList<SalesChartPoint> BuildSalesBuckets(
        IEnumerable<DailyPaidSalesRow> rows, DateTime start, DateTime end, string bucket)
    {
        // PostgreSQL groups payment records by UTC calendar day; this bounded result is then
        // folded into week/month/year buckets so the chart stays small and predictable.
        var daily = new Dictionary<DateTime, decimal>();
        foreach (var row in rows) daily[row.Date] = row.Amount;

        DateTime BucketStart(DateTime date) => bucket switch
        {
            "week" => date.AddDays(-(((int)date.DayOfWeek + 6) % 7)),
            "month" => new DateTime(date.Year, date.Month, 1, 0, 0, 0, DateTimeKind.Utc),
            "year" => new DateTime(date.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            _ => date.Date
        };

        var totals = daily.GroupBy(pair => BucketStart(pair.Key))
            .ToDictionary(group => group.Key, group => group.Sum(pair => pair.Value));
        var first = BucketStart(start);
        var last = BucketStart(end.AddDays(-1));
        var points = new List<SalesChartPoint>();
        for (var cursor = first; cursor <= last; cursor = bucket switch
        {
            "week" => cursor.AddDays(7),
            "month" => cursor.AddMonths(1),
            "year" => cursor.AddYears(1),
            _ => cursor.AddDays(1)
        })
        {
            points.Add(new SalesChartPoint(cursor, totals.GetValueOrDefault(cursor)));
        }
        return points;
    }
}
