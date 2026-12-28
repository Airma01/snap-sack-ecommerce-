using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using snap_sack_ecommerce_.Data;
using snap_sack_ecommerce_.ViewModels;

namespace snap_sack_ecommerce_.Controllers;

[Authorize(Roles = "Customer")]
public sealed class OrdersController(AppDbContext dbContext) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var orders = await dbContext.Orders.AsNoTracking()
            .Where(order => order.UserId == userId)
            .OrderByDescending(order => order.OrderDate)
            .Select(order => new CustomerOrderRowViewModel(order.OrderId, order.OrderDate, order.TotalAmount,
                order.Status, order.Payment == null ? "Unpaid" : order.Payment.PaymentStatus))
            .ToListAsync(cancellationToken);
        return View(orders);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var order = await dbContext.Orders.AsNoTracking()
            .Where(item => item.OrderId == id && item.UserId == userId)
            .Select(item => new
            {
                item.OrderId,
                item.OrderDate,
                item.Status,
                item.TotalAmount,
                PaymentStatus = item.Payment == null ? "Unpaid" : item.Payment.PaymentStatus,
                PaymentMethod = item.Payment == null ? "Not recorded" : item.Payment.PaymentMethod,
                TransactionReference = item.Payment == null ? null : item.Payment.TransactionReference,
                Address = item.DeliveryCity != null
                    ? item.DeliveryCity + ", " + item.DeliverySubCity + ", " + item.DeliverySpecificAddress + " · " + item.DeliveryPhoneNumber
                    : item.Address!.City + ", " + item.Address.SubCity + ", " + item.Address.SpecificAddress + " · " + item.Address.PhoneNumber,
                Items = item.OrderItems.Select(orderItem => new
                {
                    orderItem.ProductId,
                    orderItem.Product!.Name,
                    orderItem.Product.ImageUrl,
                    orderItem.Quantity,
                    orderItem.UnitPrice,
                    orderItem.SubTotal }).ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (order is null) return NotFound();

        var isReviewEligibleOrder = order.PaymentStatus.Equals("Paid", StringComparison.OrdinalIgnoreCase)
                                    && order.Status.Equals("Delivered", StringComparison.OrdinalIgnoreCase);
        var productIds = order.Items.Select(item => item.ProductId).Distinct().ToArray();
        List<int> reviewedProductIds = isReviewEligibleOrder
            ? await dbContext.Reviews.AsNoTracking()
                .Where(review => review.UserId == userId && productIds.Contains(review.ProductId))
                .Select(review => review.ProductId)
                .ToListAsync(cancellationToken)
            : [];

        return View(new CustomerOrderDetailsViewModel
        {
            OrderId = order.OrderId,
            OrderDate = order.OrderDate,
            OrderStatus = order.Status,
            TotalAmount = order.TotalAmount,
            PaymentStatus = order.PaymentStatus,
            PaymentMethod = order.PaymentMethod,
            TransactionReference = order.TransactionReference,
            DeliveryAddress = order.Address,
            Items = order.Items.Select(item => new CustomerOrderItemViewModel(item.ProductId, item.Name, item.ImageUrl,
                item.Quantity, item.UnitPrice, item.SubTotal, isReviewEligibleOrder
                    && !reviewedProductIds.Contains(item.ProductId))).ToList()
        });
    }

    private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
