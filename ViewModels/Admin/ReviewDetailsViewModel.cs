using System.ComponentModel.DataAnnotations;

namespace snap_sack_ecommerce_.ViewModels.Admin;

public sealed class ReviewModerationUpdateViewModel
{
    [Required]
    public string ModerationStatus { get; set; } = string.Empty;
}

public sealed class ReviewListViewModel
{
    public IReadOnlyList<ReviewListRow> Reviews { get; init; } = [];
    public string? Search { get; init; }
    public int? Rating { get; init; }
    public string? Status { get; init; }
    public PaginationViewModel Pagination { get; init; } = new(1, 1, new Dictionary<string, string?>());
}

public sealed record ReviewListRow(int ReviewId, string CustomerName, string ProductName, string? ProductImageUrl,
    int Rating, string Comment, DateTime CreatedAt, string ModerationStatus);

public sealed record ReviewDetailsViewModel(int ReviewId, string CustomerName, string CustomerEmail,
    string ProductName, string? ProductImageUrl, int Rating, string Comment, DateTime CreatedAt, string ModerationStatus);
