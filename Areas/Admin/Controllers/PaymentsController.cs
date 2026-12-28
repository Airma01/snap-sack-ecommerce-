using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using snap_sack_ecommerce_.Data;
using snap_sack_ecommerce_.Models;
using snap_sack_ecommerce_.Services;
using snap_sack_ecommerce_.ViewModels.Admin;

namespace snap_sack_ecommerce_.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public sealed class PaymentsController(AppDbContext dbContext, ILogger<PaymentsController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? search, string? status, string? method,
        int page = 1, CancellationToken cancellationToken = default)
    {
        search = CleanSearch(search);
        status = AdminPageConstants.PaymentStatuses.FirstOrDefault(item =>
            string.Equals(item, status, StringComparison.OrdinalIgnoreCase));
        method = string.IsNullOrWhiteSpace(method) ? null : method.Trim()[..Math.Min(method.Trim().Length, 80)];
        var query = dbContext.Payments.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var numericId = int.TryParse(search, out var parsedId) ? parsedId : (int?)null;
            var term = search.ToLower();
            query = query.Where(payment => (numericId.HasValue
                    && (payment.PaymentId == numericId.Value || payment.OrderId == numericId.Value))
                || payment.TransactionReference!.ToLower().Contains(term)
                || (payment.Order!.ApplicationUser!.FirstName + " " + payment.Order.ApplicationUser.LastName).ToLower().Contains(term)
                || payment.Order.ApplicationUser!.Email.ToLower().Contains(term));
        }
        if (status is not null) query = query.Where(payment => payment.PaymentStatus.ToLower() == status.ToLower());
        if (method is not null) query = query.Where(payment => payment.PaymentMethod == method);

        var routeValues = new Dictionary<string, string?> { ["search"] = search, ["status"] = status, ["method"] = method };
        var (payments, pagination) = await AdminPaging.ApplyAsync(
            query.OrderByDescending(payment => payment.PaymentDate ?? payment.Order!.OrderDate)
                .Select(payment => new PaymentListRow(payment.PaymentId, payment.OrderId,
                    payment.Order!.ApplicationUser!.FirstName + " " + payment.Order.ApplicationUser.LastName,
                    payment.Amount, payment.PaymentMethod, payment.PaymentStatus,
                    payment.TransactionReference, payment.PaymentDate)),
            page, routeValues, cancellationToken);
        var methods = await dbContext.Payments.AsNoTracking().Select(payment => payment.PaymentMethod)
            .Where(item => item != "").Distinct().OrderBy(item => item).ToListAsync(cancellationToken);
        return View(new PaymentListViewModel
        {
            Payments = payments, Search = search, Status = status, Method = method,
            Methods = methods, Pagination = pagination
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var model = await BuildDetailsAsync(id, cancellationToken);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, PaymentStatusUpdateViewModel model,
        CancellationToken cancellationToken)
    {
        var payment = await dbContext.Payments.SingleOrDefaultAsync(item => item.PaymentId == id, cancellationToken);
        if (payment is null) return NotFound();
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Enter a verification note of at least 8 characters.";
            return RedirectToAction(nameof(Details), new { id });
        }
        if (!PaymentStatusWorkflow.CanTransition(payment.PaymentStatus, model.Status, payment.PaymentMethod))
        {
            TempData["ErrorMessage"] = "That payment status transition is not allowed.";
            return RedirectToAction(nameof(Details), new { id });
        }
        if (string.Equals(model.Status, "Paid", StringComparison.OrdinalIgnoreCase)
            && !PaymentStatusWorkflow.AllowsManualPaidVerification(payment.PaymentMethod))
        {
            TempData["ErrorMessage"] = "This payment method requires provider confirmation. No payment gateway is configured, so it cannot be marked paid here.";
            return RedirectToAction(nameof(Details), new { id });
        }
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var adminUserId)) return Forbid();

        var nextStatus = AdminPageConstants.PaymentStatuses.First(item =>
            string.Equals(item, model.Status, StringComparison.OrdinalIgnoreCase));
        var previousStatus = payment.PaymentStatus;
        payment.PaymentStatus = nextStatus;
        if (nextStatus == "Paid" && payment.PaymentDate is null) payment.PaymentDate = DateTime.UtcNow;
        dbContext.PaymentStatusChanges.Add(new PaymentStatusChange
        {
            PaymentId = payment.PaymentId,
            PreviousStatus = previousStatus,
            NewStatus = nextStatus,
            ChangedByUserId = adminUserId,
            ChangedAt = DateTime.UtcNow,
            Note = model.Note.Trim()
        });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Could not update payment status for payment {PaymentId}.", id);
            TempData["ErrorMessage"] = "The payment status could not be updated.";
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["SuccessMessage"] = $"Payment #{id} status updated to {nextStatus}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<PaymentDetailsViewModel?> BuildDetailsAsync(int id, CancellationToken cancellationToken)
    {
        var payment = await dbContext.Payments.AsNoTracking()
            .Where(item => item.PaymentId == id)
            .Select(item => new
            {
                item.PaymentId, item.OrderId, item.Amount, item.PaymentMethod, item.PaymentStatus,
                item.TransactionReference, item.PaymentDate,
                CustomerName = item.Order!.ApplicationUser!.FirstName + " " + item.Order.ApplicationUser.LastName,
                CustomerEmail = item.Order.ApplicationUser!.Email
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (payment is null) return null;

        var history = await (from change in dbContext.PaymentStatusChanges.AsNoTracking()
                             join user in dbContext.ApplicationUsers.AsNoTracking()
                                 on change.ChangedByUserId equals user.UserId
                             where change.PaymentId == id
                             orderby change.ChangedAt descending
                             select new PaymentHistoryRow(change.PreviousStatus, change.NewStatus, change.ChangedAt,
                                 user.FirstName + " " + user.LastName, change.Note))
            .ToListAsync(cancellationToken);
        return new PaymentDetailsViewModel(payment.PaymentId, payment.OrderId, payment.CustomerName,
            payment.CustomerEmail, payment.Amount, payment.PaymentMethod, payment.PaymentStatus,
            payment.TransactionReference, payment.PaymentDate, history,
            PaymentStatusWorkflow.Next(payment.PaymentStatus, payment.PaymentMethod));
    }

    private static string? CleanSearch(string? search) =>
        string.IsNullOrWhiteSpace(search) ? null : search.Trim()[..Math.Min(search.Trim().Length, 100)];
}
