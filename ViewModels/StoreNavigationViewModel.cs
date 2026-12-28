namespace snap_sack_ecommerce_.ViewModels;

public sealed class StoreNavigationViewModel
{
    public string? CustomerName { get; init; }
    public bool IsCustomer { get; init; }
    public bool IsAdmin { get; init; }
    public int CartCount { get; init; }
    public int WishlistCount { get; init; }
    public IReadOnlyList<CategoryOptionViewModel> Categories { get; init; } = [];
}
