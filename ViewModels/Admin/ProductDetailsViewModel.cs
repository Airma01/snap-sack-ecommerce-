namespace snap_sack_ecommerce_.ViewModels.Admin;

public sealed record ProductDetailsViewModel(
    int ProductId,
    string Name,
    string Description,
    decimal Price,
    int StockQuantity,
    bool IsAvailable,
    string? ImageUrl,
    DateTime CreatedAt,
    string CategoryName,
    int OrderLineCount);
