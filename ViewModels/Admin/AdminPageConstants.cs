namespace snap_sack_ecommerce_.ViewModels.Admin;

public static class AdminPageConstants
{
    public const int PageSize = 12;
    public static readonly string[] OrderStatuses = ["Pending", "Confirmed", "Processing", "Shipped", "Delivered", "Cancelled"];
    public static readonly string[] PaymentStatuses = ["Pending", "Paid", "Failed", "Refunded"];
    public static readonly string[] ReviewStatuses = ["Pending", "Approved", "Hidden"];
}
