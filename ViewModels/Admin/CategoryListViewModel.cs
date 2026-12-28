namespace snap_sack_ecommerce_.ViewModels.Admin;

public sealed class CategoryListViewModel
{
    public IReadOnlyList<CategoryListRow> Categories { get; init; } = [];
    public string? Search { get; init; }
    public PaginationViewModel Pagination { get; init; } = new(1, 1, new Dictionary<string, string?>());
}

public sealed record CategoryListRow(int CategoryId, string Name, string Description, int ProductCount);
public sealed record CategoryDetailsViewModel(int CategoryId, string Name, string Description, int ProductCount,
    IReadOnlyList<ProductListRow> Products);
