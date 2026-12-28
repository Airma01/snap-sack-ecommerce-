namespace snap_sack_ecommerce_.ViewModels.Admin;

public sealed class CustomerListViewModel
{
    public IReadOnlyList<CustomerListRow> Customers { get; init; } = [];
    public string? Search { get; init; }
    public PaginationViewModel Pagination { get; init; } = new(1, 1, new Dictionary<string, string?>());
}

public sealed record CustomerListRow(int UserId, string FirstName, string LastName, string Email,
    string PhoneNumber, DateTime CreatedAt, int TotalOrders, decimal PaidSpending);

public sealed record CustomerDetailsViewModel(int UserId, string FirstName, string LastName, string Email,
    string PhoneNumber, DateTime CreatedAt, IReadOnlyList<CustomerOrderRow> Orders);

public sealed record CustomerOrderRow(int OrderId, DateTime OrderDate, decimal TotalAmount,
    string OrderStatus, string PaymentStatus);
