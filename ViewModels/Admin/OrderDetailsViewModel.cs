using System.ComponentModel.DataAnnotations;

namespace snap_sack_ecommerce_.ViewModels.Admin;

public sealed class OrderStatusUpdateViewModel
{
    [Required]
    public string Status { get; set; } = string.Empty;
}

public sealed record OrderDetailsViewModel(
    int OrderId,
    string CustomerName,
    string CustomerEmail,
    DateTime OrderDate,
    DateTime UpdatedAt,
    string Status,
    decimal TotalAmount,
    string City,
    string SubCity,
    string SpecificAddress,
    string PhoneNumber,
    string PaymentMethod,
    string PaymentStatus,
    IReadOnlyList<OrderItemDetailsRow> Items,
    IReadOnlyList<string> PermittedNextStatuses);

public sealed record OrderItemDetailsRow(int ProductId, string ProductName, string? ImageUrl, int Quantity,
    decimal UnitPrice, decimal SubTotal);

public sealed class OrderListViewModel
{
    public IReadOnlyList<OrderListRow> Orders { get; init; } = [];
    public string? Search { get; init; }
    public string? Status { get; init; }
    public DateTime? From { get; init; }
    public DateTime? To { get; init; }
    public PaginationViewModel Pagination { get; init; } = new(1, 1, new Dictionary<string, string?>());
}

public sealed record OrderListRow(int OrderId, string CustomerName, DateTime OrderDate, decimal TotalAmount,
    string PaymentMethod, string PaymentStatus, string Status);
