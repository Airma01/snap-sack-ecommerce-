using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using snap_sack_ecommerce_.Data;
using snap_sack_ecommerce_.Models;
using snap_sack_ecommerce_.ViewModels;

namespace snap_sack_ecommerce_.Controllers;

[Authorize(Roles = "Customer")]
public sealed class ReviewsController(AppDbContext dbContext) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var reviews = await dbContext.Reviews.AsNoTracking()
            .Where(review => review.UserId == userId)
            .OrderByDescending(review => review.CreatedAt)
            .Select(review => new CustomerReviewRowViewModel(review.ReviewId, review.ProductId,
                review.Product!.Name, review.Product.ImageUrl, review.Rating, review.Comment,
                review.ModerationStatus, review.CreatedAt))
            .ToListAsync(cancellationToken);
        return View(reviews);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int productId, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!await CanReviewAsync(userId, productId, cancellationToken)) return Forbid();
        if (await dbContext.Reviews.AnyAsync(review => review.UserId == userId && review.ProductId == productId, cancellationToken))
        {
            TempData["ErrorMessage"] = "You’ve already reviewed this product.";
            return RedirectToAction("Details", "Catalog", new { id = productId });
        }
        var product = await dbContext.Products.AsNoTracking()
            .Where(item => item.ProductId == productId)
            .Select(item => item.Name)
            .SingleOrDefaultAsync(cancellationToken);
        if (product is null) return NotFound();
        ViewData["ProductName"] = product;
        ViewData["ReviewId"] = null;
        return View("Form", new ProductReviewFormViewModel { ProductId = productId, Rating = 5 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductReviewFormViewModel model, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!ModelState.IsValid) return await ReturnCreateViewAsync(model, cancellationToken);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        if (!await CanReviewAsync(userId, model.ProductId, cancellationToken))
        {
            await transaction.RollbackAsync(cancellationToken);
            return Forbid();
        }
        if (await dbContext.Reviews.AnyAsync(review => review.UserId == userId && review.ProductId == model.ProductId, cancellationToken))
        {
            await transaction.RollbackAsync(cancellationToken);
            ModelState.AddModelError(string.Empty, "You’ve already reviewed this product.");
            return await ReturnCreateViewAsync(model, cancellationToken);
        }
        dbContext.Reviews.Add(new Review
        {
            ProductId = model.ProductId,
            UserId = userId,
            Rating = model.Rating,
            Comment = model.Comment.Trim(),
            ModerationStatus = "Pending",
            CreatedAt = DateTime.UtcNow
        });
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.SerializationFailure)
        {
            await transaction.RollbackAsync(cancellationToken);
            ModelState.AddModelError(string.Empty, "A review for this product was just submitted from your account.");
            return await ReturnCreateViewAsync(model, cancellationToken);
        }
        TempData["SuccessMessage"] = "Your review was submitted for moderation.";
        return RedirectToAction("Details", "Catalog", new { id = model.ProductId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var review = await dbContext.Reviews.AsNoTracking()
            .SingleOrDefaultAsync(item => item.ReviewId == id && item.UserId == GetUserId(), cancellationToken);
        if (review is null) return NotFound();
        ViewData["ProductName"] = await dbContext.Products.AsNoTracking()
            .Where(product => product.ProductId == review.ProductId).Select(product => product.Name)
            .SingleOrDefaultAsync(cancellationToken);
        ViewData["ReviewId"] = id;
        return View("Form", new ProductReviewFormViewModel { ProductId = review.ProductId, Rating = review.Rating, Comment = review.Comment });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProductReviewFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            ViewData["ReviewId"] = id;
            ViewData["ProductName"] = await dbContext.Products.AsNoTracking().Where(product => product.ProductId == model.ProductId)
                .Select(product => product.Name).SingleOrDefaultAsync(cancellationToken);
            return View("Form", model);
        }
        var review = await dbContext.Reviews.SingleOrDefaultAsync(
            item => item.ReviewId == id && item.UserId == GetUserId(), cancellationToken);
        if (review is null) return NotFound();
        if (review.ProductId != model.ProductId) return BadRequest();
        review.Rating = model.Rating;
        review.Comment = model.Comment.Trim();
        review.ModerationStatus = "Pending";
        review.CreatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = "Your updated review was submitted for moderation.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var review = await dbContext.Reviews.SingleOrDefaultAsync(
            item => item.ReviewId == id && item.UserId == GetUserId(), cancellationToken);
        if (review is null) return NotFound();
        dbContext.Reviews.Remove(review);
        await dbContext.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = "Your review has been deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> CanReviewAsync(int userId, int productId, CancellationToken cancellationToken) =>
        await dbContext.Orders.AsNoTracking().AnyAsync(order => order.UserId == userId
            && order.Status.ToLower() == "delivered"
            && order.Payment != null && order.Payment.PaymentStatus.ToLower() == "paid"
            && order.OrderItems.Any(item => item.ProductId == productId), cancellationToken);

    private async Task<IActionResult> ReturnCreateViewAsync(ProductReviewFormViewModel model, CancellationToken cancellationToken)
    {
        ViewData["ReviewId"] = null;
        ViewData["ProductName"] = await dbContext.Products.AsNoTracking()
            .Where(product => product.ProductId == model.ProductId)
            .Select(product => product.Name)
            .SingleOrDefaultAsync(cancellationToken);
        return View("Form", model);
    }

    private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
