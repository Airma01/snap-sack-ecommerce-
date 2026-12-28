using Microsoft.EntityFrameworkCore;
using snap_sack_ecommerce_.Data;
using snap_sack_ecommerce_.Models;
using snap_sack_ecommerce_.ViewModels;

namespace snap_sack_ecommerce_.Services;

public static class StorefrontProductQueries
{
    private sealed record ProductBase(int ProductId, int CategoryId, string Name, string Description, decimal Price, string? ImageUrl,
        string CategoryName, int StockQuantity, bool IsAvailable);

    public static async Task<IReadOnlyList<StoreProductCard>> ToCardsAsync(
        AppDbContext dbContext,
        IQueryable<Product> products,
        CancellationToken cancellationToken)
    {
        var rows = await products.Select(product => new ProductBase(
                product.ProductId,
                product.CategoryId,
                product.Name,
                product.Description,
                product.Price,
                product.ImageUrl,
                product.Category!.Name,
                product.StockQuantity,
                product.IsAvailable))
            .ToListAsync(cancellationToken);

        if (rows.Count == 0) return [];
        var ids = rows.Select(row => row.ProductId).ToArray();
        var ratings = await dbContext.Reviews.AsNoTracking()
            .Where(review => ids.Contains(review.ProductId) && review.ModerationStatus == "Approved")
            .GroupBy(review => review.ProductId)
            .Select(group => new { ProductId = group.Key, Average = group.Average(review => (double)review.Rating), Count = group.Count() })
            .ToListAsync(cancellationToken);
        var lookup = ratings.ToDictionary(item => item.ProductId);

        return rows.Select(row => new StoreProductCard(
                row.ProductId,
                row.CategoryId,
                row.Name,
                row.Description,
                row.Price,
                row.ImageUrl,
                row.CategoryName,
                row.StockQuantity,
                lookup.TryGetValue(row.ProductId, out var rating) ? rating.Average : 0,
                lookup.TryGetValue(row.ProductId, out rating) ? rating.Count : 0,
                row.IsAvailable))
            .ToList();
    }

    public static IQueryable<Product> Available(AppDbContext dbContext) =>
        dbContext.Products.AsNoTracking().Where(product => product.IsAvailable);
}
