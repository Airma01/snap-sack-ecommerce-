using Microsoft.AspNetCore.Mvc.Rendering;

namespace snap_sack_ecommerce_.ViewModels.Admin;

public sealed class ProductListViewModel
{
    public IReadOnlyList<ProductListRow> Products { get; init; } = [];
    public IReadOnlyList<SelectListItem> Categories { get; init; } = [];
    public string? Search { get; init; }
    public int? CategoryId { get; init; }
    public string? Availability { get; init; }
    public string Sort { get; init; } = "newest";
    public PaginationViewModel Pagination { get; init; } = new(1, 1, new Dictionary<string, string?>());
}

public sealed record ProductListRow(
    int ProductId, string Name, string? ImageUrl, string CategoryName, decimal Price,
    int StockQuantity, bool IsAvailable, DateTime CreatedAt);
