using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using snap_sack_ecommerce_.Data;
using snap_sack_ecommerce_.Services;
using snap_sack_ecommerce_.ViewModels.Admin;

namespace snap_sack_ecommerce_.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public sealed class CustomersController(AppDbContext dbContext) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? search, int page = 1, CancellationToken cancellationToken = default)
    {
        search = CleanSearch(search);
        var query = dbContext.ApplicationUsers.AsNoTracking().Where(user => user.Role == "Customer");
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.ToLower();
            query = query.Where(user => user.Email.ToLower().Contains(term)
                || (user.FirstName + " " + user.LastName).ToLower().Contains(term)
                || user.FirstName.ToLower().Contains(term) || user.LastName.ToLower().Contains(term));
        }

        var (baseRows, pagination) = await AdminPaging.ApplyAsync(
            query.OrderByDescending(user => user.CreatedAt)
                .Select(user => new CustomerBaseRow(user.UserId, user.FirstName, user.LastName, user.Email,
                    user.PhoneNumber, user.CreatedAt, user.Orders.Count())),
            page, new Dictionary<string, string?> { ["search"] = search }, cancellationToken);
        var ids = baseRows.Select(user => user.UserId).ToArray();
        var spending = await dbContext.Orders.AsNoTracking()
            .Where(order => ids.Contains(order.UserId) && order.Payment != null
                && order.Payment.PaymentStatus.ToLower() == "paid")
            .GroupBy(order => order.UserId)
            .Select(group => new { UserId = group.Key, Amount = group.Sum(order => order.Payment!.Amount) })
            .ToDictionaryAsync(item => item.UserId, item => item.Amount, cancellationToken);
        var rows = baseRows.Select(user => new CustomerListRow(user.UserId, user.FirstName, user.LastName,
            user.Email, user.PhoneNumber, user.CreatedAt, user.TotalOrders,
            spending.GetValueOrDefault(user.UserId))).ToList();
        return View(new CustomerListViewModel { Customers = rows, Search = search, Pagination = pagination });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var customer = await dbContext.ApplicationUsers.AsNoTracking()
            .Where(user => user.UserId == id && user.Role == "Customer")
            .Select(user => new
            {
                user.UserId, user.FirstName, user.LastName, user.Email, user.PhoneNumber, user.CreatedAt,
                Orders = user.Orders.OrderByDescending(order => order.OrderDate)
                    .Select(order => new CustomerOrderRow(order.OrderId, order.OrderDate, order.TotalAmount,
                        order.Status, order.Payment == null ? "Unpaid" : order.Payment.PaymentStatus)).ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (customer is null) return NotFound();
        return View(new CustomerDetailsViewModel(customer.UserId, customer.FirstName, customer.LastName,
            customer.Email, customer.PhoneNumber, customer.CreatedAt, customer.Orders));
    }

    private sealed record CustomerBaseRow(int UserId, string FirstName, string LastName, string Email,
        string PhoneNumber, DateTime CreatedAt, int TotalOrders);

    private static string? CleanSearch(string? search) =>
        string.IsNullOrWhiteSpace(search) ? null : search.Trim()[..Math.Min(search.Trim().Length, 100)];
}
