namespace snap_sack_ecommerce_.ViewModels.Admin;

public sealed record PaginationViewModel(
    int Page,
    int TotalPages,
    IReadOnlyDictionary<string, string?> RouteValues);
