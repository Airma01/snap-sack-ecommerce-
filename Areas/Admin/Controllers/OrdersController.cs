using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using snap_sack_ecommerce_.Data;
using snap_sack_ecommerce_.Services;
using snap_sack_ecommerce_.ViewModels.Admin;

namespace snap_sack_ecommerce_.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public sealed class OrdersController(AppDbContext dbContext, ILogger<OrdersController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? search, string? status, DateTime? from, DateTime? to,
        int page = 1, CancellationToken cancellationToken = default)
    {
        search = CleanSearch(search);
        status = AdminPageConstants.OrderStatuses.FirstOrDefault(item =>
            string.Equals(item, status, StringComparison.OrdinalIgnoreCase));
        var query = dbContext.Orders.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var numericId = int.TryParse(search, out var parsedId) ? parsedId : (int?)null;
            var term = search.ToLower();
            query = query.Where(order =>
                (numericId.HasValue && order.OrderId == numericId.Value)
                || (order.ApplicationUser!.FirstName + " " + order.ApplicationUser.LastName).ToLower().Contains(term)
                || order.ApplicationUser!.Email.ToLower().Contains(term));
        }
        if (status is not null) query = query.Where(order => order.Status.ToLower() == status.ToLower());
        if (from.HasValue)
        {
            var fromUtc = DateTime.SpecifyKind(from.Value.Date, DateTimeKind.Utc);
            query = query.Where(order => order.OrderDate >= fromUtc);
        }
        if (to.HasValue)
        {
            var toExclusiveUtc = DateTime.SpecifyKind(to.Value.Date.AddDays(1), DateTimeKind.Utc);
            query = query.Where(order => order.OrderDate < toExclusiveUtc);
        }

        var routeValues = new Dictionary<string, string?>
        {
            ["search"] = search, ["status"] = status,
            ["from"] = from?.ToString("yyyy-MM-dd"), ["to"] = to?.ToString("yyyy-MM-dd")
        };
        var (orders, pagination) = await AdminPaging.ApplyAsync(
            query.OrderByDescending(order => order.OrderDate)
                .Select(order => new OrderListRow(order.OrderId,
                    order.ApplicationUser!.FirstName + " " + order.ApplicationUser.LastName,
                    order.OrderDate, order.TotalAmount, order.Payment == null ? "—" : order.Payment.PaymentMethod,
                    order.Payment == null ? "Unpaid" : order.Payment.PaymentStatus, order.Status)),
            page, routeValues, cancellationToken);
        return View(new OrderListViewModel
        {
            Orders = orders, Search = search, Status = status, From = from, To = to, Pagination = pagination
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var order = await dbContext.Orders.AsNoTracking()
            .Include(item => item.ApplicationUser)
            .Include(item => item.Address)
            .Include(item => item.Payment)
            .Include(item => item.OrderItems).ThenInclude(item => item.Product)
            .SingleOrDefaultAsync(item => item.OrderId == id, cancellationToken);
        if (order is null) return NotFound();

        var model = new OrderDetailsViewModel(
            order.OrderId,
            $"{order.ApplicationUser?.FirstName} {order.ApplicationUser?.LastName}".Trim(),
            order.ApplicationUser?.Email ?? string.Empty,
            order.OrderDate,
            order.UpdatedAt,
            order.Status,
            order.TotalAmount,
            order.DeliveryCity ?? order.Address?.City ?? string.Empty,
            order.DeliverySubCity ?? order.Address?.SubCity ?? string.Empty,
            order.DeliverySpecificAddress ?? order.Address?.SpecificAddress ?? string.Empty,
            order.DeliveryPhoneNumber ?? order.Address?.PhoneNumber ?? string.Empty,
            order.Payment?.PaymentMethod ?? "—",
            order.Payment?.PaymentStatus ?? "Unpaid",
            order.OrderItems.Select(item => new OrderItemDetailsRow(item.ProductId,
                item.Product?.Name ?? "Removed product", item.Product?.ImageUrl, item.Quantity,
                item.UnitPrice, item.SubTotal)).ToList(),
            OrderStatusWorkflow.Next(order.Status));
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, OrderStatusUpdateViewModel model,
        CancellationToken cancellationToken)
    {
        var order = await dbContext.Orders.SingleOrDefaultAsync(item => item.OrderId == id, cancellationToken);
        if (order is null) return NotFound();
        if (!OrderStatusWorkflow.CanTransition(order.Status, model.Status))
        {
            TempData["ErrorMessage"] = "That order status transition is not allowed.";
            return RedirectToAction(nameof(Details), new { id });
        }

        order.Status = AdminPageConstants.OrderStatuses.First(status =>
            string.Equals(status, model.Status, StringComparison.OrdinalIgnoreCase));
        order.UpdatedAt = DateTime.UtcNow;
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Could not update order status for order {OrderId}.", id);
            TempData["ErrorMessage"] = "The order status could not be updated.";
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["SuccessMessage"] = $"Order #{id} status updated to {order.Status}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private static string? CleanSearch(string? search) =>
        string.IsNullOrWhiteSpace(search) ? null : search.Trim()[..Math.Min(search.Trim().Length, 100)];
}
