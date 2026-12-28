using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using snap_sack_ecommerce_.Data;
using snap_sack_ecommerce_.Services;
using snap_sack_ecommerce_.ViewModels.Admin;

namespace snap_sack_ecommerce_.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public sealed class ReviewsController(AppDbContext dbContext, ILogger<ReviewsController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? search, int? rating, string? status,
        int page = 1, CancellationToken cancellationToken = default)
    {
        search = CleanSearch(search);
        rating = rating is >= 1 and <= 5 ? rating : null;
        status = AdminPageConstants.ReviewStatuses.FirstOrDefault(item =>
            string.Equals(item, status, StringComparison.OrdinalIgnoreCase));
        var query = dbContext.Reviews.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.ToLower();
            query = query.Where(review => review.Comment.ToLower().Contains(term)
                || review.Product!.Name.ToLower().Contains(term)
                || review.ApplicationUser!.Email.ToLower().Contains(term)
                || (review.ApplicationUser.FirstName + " " + review.ApplicationUser.LastName).ToLower().Contains(term));
        }
        if (rating.HasValue) query = query.Where(review => review.Rating == rating.Value);
        if (status is not null) query = query.Where(review => review.ModerationStatus == status);

        var routeValues = new Dictionary<string, string?>
        {
            ["search"] = search, ["rating"] = rating?.ToString(), ["status"] = status
        };
        var (reviews, pagination) = await AdminPaging.ApplyAsync(
            query.OrderByDescending(review => review.CreatedAt)
                .Select(review => new ReviewListRow(review.ReviewId,
                    review.ApplicationUser!.FirstName + " " + review.ApplicationUser.LastName,
                    review.Product!.Name, review.Product.ImageUrl, review.Rating, review.Comment,
                    review.CreatedAt, review.ModerationStatus)),
            page, routeValues, cancellationToken);
        return View(new ReviewListViewModel
        {
            Reviews = reviews, Search = search, Rating = rating, Status = status, Pagination = pagination
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var review = await dbContext.Reviews.AsNoTracking()
            .Where(item => item.ReviewId == id)
            .Select(item => new ReviewDetailsViewModel(item.ReviewId,
                item.ApplicationUser!.FirstName + " " + item.ApplicationUser.LastName,
                item.ApplicationUser.Email, item.Product!.Name, item.Product.ImageUrl, item.Rating, item.Comment,
                item.CreatedAt, item.ModerationStatus))
            .SingleOrDefaultAsync(cancellationToken);
        return review is null ? NotFound() : View(review);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateModeration(int id, ReviewModerationUpdateViewModel model,
        CancellationToken cancellationToken)
    {
        var review = await dbContext.Reviews.SingleOrDefaultAsync(item => item.ReviewId == id, cancellationToken);
        if (review is null) return NotFound();
        var status = AdminPageConstants.ReviewStatuses.FirstOrDefault(item =>
            string.Equals(item, model.ModerationStatus, StringComparison.OrdinalIgnoreCase));
        if (!ModelState.IsValid || status is null)
        {
            TempData["ErrorMessage"] = "Choose a valid review status.";
            return RedirectToAction(nameof(Details), new { id });
        }

        review.ModerationStatus = status;
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Could not moderate review {ReviewId}.", id);
            TempData["ErrorMessage"] = "The review status could not be updated.";
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["SuccessMessage"] = $"Review marked {status.ToLowerInvariant()}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var review = await dbContext.Reviews.SingleOrDefaultAsync(item => item.ReviewId == id, cancellationToken);
        if (review is null) return NotFound();
        dbContext.Reviews.Remove(review);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Could not remove review {ReviewId}.", id);
            TempData["ErrorMessage"] = "The review could not be removed.";
            return RedirectToAction(nameof(Details), new { id });
        }
        TempData["SuccessMessage"] = "Review removed.";
        return RedirectToAction(nameof(Index));
    }

    private static string? CleanSearch(string? search) =>
        string.IsNullOrWhiteSpace(search) ? null : search.Trim()[..Math.Min(search.Trim().Length, 120)];
}
