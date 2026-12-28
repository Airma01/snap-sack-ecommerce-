using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using snap_sack_ecommerce_.Data;
using snap_sack_ecommerce_.Models;
using snap_sack_ecommerce_.Services;
using snap_sack_ecommerce_.ViewModels;

namespace snap_sack_ecommerce_.Controllers;

public sealed class HomeController(AppDbContext dbContext) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var categories = await dbContext.Categories.AsNoTracking()
            .OrderBy(category => category.Name)
            .Take(6)
            .Select(category => new StoreCategoryCard(category.CategoryId, category.Name,
                category.Description, category.Products.Count(product => product.IsAvailable)))
            .ToListAsync(cancellationToken);

        var newArrivals = await StorefrontProductQueries.ToCardsAsync(dbContext,
            StorefrontProductQueries.Available(dbContext).OrderByDescending(product => product.CreatedAt).Take(8),
            cancellationToken);

        var featuredIds = await dbContext.Reviews.AsNoTracking()
            .Where(review => review.ModerationStatus == "Approved" && review.Product!.IsAvailable)
            .GroupBy(review => review.ProductId)
            .Select(group => new { ProductId = group.Key, Average = group.Average(review => (double)review.Rating), Count = group.Count() })
            .OrderByDescending(item => item.Average)
            .ThenByDescending(item => item.Count)
            .Select(item => item.ProductId)
            .Take(4)
            .ToListAsync(cancellationToken);
        var featuredProducts = featuredIds.Count == 0
            ? Array.Empty<StoreProductCard>()
            : (await StorefrontProductQueries.ToCardsAsync(dbContext,
                    StorefrontProductQueries.Available(dbContext).Where(product => featuredIds.Contains(product.ProductId)),
                    cancellationToken))
                .OrderByDescending(product => product.AverageRating)
                .ThenByDescending(product => product.ReviewCount)
                .ToArray();

        var bestSellerIds = await (
            from item in dbContext.OrderItems.AsNoTracking()
            join order in dbContext.Orders.AsNoTracking() on item.OrderId equals order.OrderId
            join payment in dbContext.Payments.AsNoTracking() on order.OrderId equals payment.OrderId
            join product in dbContext.Products.AsNoTracking() on item.ProductId equals product.ProductId
            where product.IsAvailable && payment.PaymentStatus.ToLower() == "paid"
            group item by item.ProductId into grouped
            orderby grouped.Sum(item => item.Quantity) descending
            select grouped.Key)
            .Take(8)
            .ToListAsync(cancellationToken);
        var bestSellerProducts = bestSellerIds.Count == 0
            ? Array.Empty<StoreProductCard>()
            : (await StorefrontProductQueries.ToCardsAsync(dbContext,
                    StorefrontProductQueries.Available(dbContext).Where(product => bestSellerIds.Contains(product.ProductId)),
                    cancellationToken))
                .OrderByDescending(product => bestSellerIds.IndexOf(product.ProductId))
                .ToArray();

        var customerReviews = await dbContext.Reviews.AsNoTracking()
            .Where(review => review.ModerationStatus == "Approved")
            .OrderByDescending(review => review.CreatedAt)
            .Take(3)
            .Select(review => new HomeReviewCard(
                review.ApplicationUser!.FirstName,
                review.Product!.Name,
                review.Rating,
                review.Comment,
                review.CreatedAt))
            .ToListAsync(cancellationToken);

        return View(new StorefrontHomeViewModel
        {
            Categories = categories,
            FeaturedProducts = featuredProducts,
            NewArrivals = newArrivals,
            BestSellers = bestSellerProducts,
            CustomerReviews = customerReviews
        });
    }

    [HttpGet]
    public IActionResult Privacy() => View();

    [HttpGet]
    public IActionResult Terms() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
