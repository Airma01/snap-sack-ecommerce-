using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using snap_sack_ecommerce_.Data;
using snap_sack_ecommerce_.Services;
using snap_sack_ecommerce_.ViewModels;

namespace snap_sack_ecommerce_.Controllers;

[AllowAnonymous]
public sealed class CatalogController(AppDbContext dbContext) : Controller
{
    private const int PageSize = 12;

    [HttpGet]
    public async Task<IActionResult> Products(
        string? search,
        int? categoryId,
        decimal? minimumPrice,
        decimal? maximumPrice,
        string? availability,
        string? sort,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        minimumPrice = minimumPrice < 0 ? null : minimumPrice;
        maximumPrice = maximumPrice < 0 ? null : maximumPrice;
        if (minimumPrice.HasValue && maximumPrice.HasValue && minimumPrice > maximumPrice)
            (minimumPrice, maximumPrice) = (maximumPrice, minimumPrice);
        sort = NormalizeSort(sort);

        var query = StorefrontProductQueries.Available(dbContext);
        if (search is not null) query = query.Where(product => product.Name.ToLower().Contains(search.ToLower()));
        if (categoryId.HasValue) query = query.Where(product => product.CategoryId == categoryId.Value);
        if (minimumPrice.HasValue) query = query.Where(product => product.Price >= minimumPrice.Value);
        if (maximumPrice.HasValue) query = query.Where(product => product.Price <= maximumPrice.Value);
        if (availability == "in-stock") query = query.Where(product => product.StockQuantity > 0);
        if (availability == "out-of-stock") query = query.Where(product => product.StockQuantity == 0);

        query = sort switch
        {
            "price-low" => query.OrderBy(product => product.Price).ThenBy(product => product.Name),
            "price-high" => query.OrderByDescending(product => product.Price).ThenBy(product => product.Name),
            "popular" => query.OrderByDescending(product => product.OrderItems
                .Where(item => item.Order!.Payment != null && item.Order.Payment.PaymentStatus.ToLower() == "paid")
                .Sum(item => (int?)item.Quantity) ?? 0).ThenBy(product => product.Name),
            _ => query.OrderByDescending(product => product.CreatedAt).ThenByDescending(product => product.ProductId)
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var pageCount = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
        page = Math.Clamp(page, 1, pageCount);
        var products = await StorefrontProductQueries.ToCardsAsync(dbContext,
            query.Skip((page - 1) * PageSize).Take(PageSize), cancellationToken);
        var categories = await dbContext.Categories.AsNoTracking().OrderBy(category => category.Name)
            .Select(category => new CategoryOptionViewModel(category.CategoryId, category.Name))
            .ToListAsync(cancellationToken);

        return View(new ProductCatalogViewModel
        {
            Products = products,
            Categories = categories,
            Search = search,
            CategoryId = categoryId,
            MinimumPrice = minimumPrice,
            MaximumPrice = maximumPrice,
            Sort = sort,
            Page = page,
            PageCount = pageCount,
            TotalCount = totalCount
        });
    }

    [HttpGet]
    public async Task<IActionResult> Categories(CancellationToken cancellationToken)
    {
        var categories = await dbContext.Categories.AsNoTracking()
            .OrderBy(category => category.Name)
            .Select(category => new StoreCategoryCard(category.CategoryId, category.Name,
                category.Description, category.Products.Count(product => product.IsAvailable)))
            .ToListAsync(cancellationToken);
        return View(new StoreCategoryViewModel { Categories = categories });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var product = StorefrontProductQueries.Available(dbContext).Where(item => item.ProductId == id);
        var cards = await StorefrontProductQueries.ToCardsAsync(dbContext, product, cancellationToken);
        if (cards.Count == 0) return NotFound();
        var card = cards[0];

        var reviews = await dbContext.Reviews.AsNoTracking()
            .Where(review => review.ProductId == id && review.ModerationStatus == "Approved")
            .OrderByDescending(review => review.CreatedAt)
            .Take(30)
            .Select(review => new PublicReviewViewModel(
                review.ReviewId,
                review.ApplicationUser!.FirstName + " " + review.ApplicationUser.LastName,
                review.Rating,
                review.Comment,
                review.CreatedAt))
            .ToListAsync(cancellationToken);

        var related = await StorefrontProductQueries.ToCardsAsync(dbContext,
            StorefrontProductQueries.Available(dbContext)
                .Where(item => item.CategoryId == card.CategoryId && item.ProductId != id)
                .OrderByDescending(item => item.CreatedAt)
                .Take(4), cancellationToken);

        var userId = User.IsInRole("Customer") && int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var parsedId)
            ? parsedId
            : (int?)null;
        var canReview = userId.HasValue && await dbContext.Orders.AsNoTracking()
            .AnyAsync(order => order.UserId == userId.Value
                && order.Status.ToLower() == "delivered"
                && order.Payment != null
                && order.Payment.PaymentStatus.ToLower() == "paid"
                && order.OrderItems.Any(item => item.ProductId == id), cancellationToken);
        var hasReviewed = userId.HasValue && await dbContext.Reviews.AsNoTracking()
            .AnyAsync(review => review.UserId == userId.Value && review.ProductId == id, cancellationToken);

        return View(new ProductDetailsPageViewModel
        {
            Product = card,
            RelatedProducts = related,
            Reviews = reviews,
            CanReview = canReview,
            HasReviewed = hasReviewed
        });
    }

    private static string NormalizeSort(string? sort) => sort switch
    {
        "price-low" => "price-low",
        "price-high" => "price-high",
        "popular" => "popular",
        _ => "newest"
    };
}
