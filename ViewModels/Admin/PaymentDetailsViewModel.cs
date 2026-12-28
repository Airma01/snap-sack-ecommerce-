using System.ComponentModel.DataAnnotations;

namespace snap_sack_ecommerce_.ViewModels.Admin;

public sealed class PaymentStatusUpdateViewModel
{
    [Required]
    public string Status { get; set; } = string.Empty;
    [Required, StringLength(500, MinimumLength = 8)]
    public string Note { get; set; } = string.Empty;
}

public sealed class PaymentListViewModel
{
    public IReadOnlyList<PaymentListRow> Payments { get; init; } = [];
    public IReadOnlyList<string> Methods { get; init; } = [];
    public string? Search { get; init; }
    public string? Status { get; init; }
    public string? Method { get; init; }
    public PaginationViewModel Pagination { get; init; } = new(1, 1, new Dictionary<string, string?>());
}

public sealed record PaymentListRow(int PaymentId, int OrderId, string CustomerName, decimal Amount,
    string PaymentMethod, string PaymentStatus, string? TransactionReference, DateTime? PaymentDate);

public sealed record PaymentDetailsViewModel(int PaymentId, int OrderId, string CustomerName, string CustomerEmail,
    decimal Amount, string PaymentMethod, string PaymentStatus, string? TransactionReference, DateTime? PaymentDate,
    IReadOnlyList<PaymentHistoryRow> History, IReadOnlyList<string> PermittedNextStatuses);

public sealed record PaymentHistoryRow(string PreviousStatus, string NewStatus, DateTime ChangedAt,
    string ChangedBy, string Note);
