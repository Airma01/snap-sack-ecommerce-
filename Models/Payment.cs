using System.ComponentModel.DataAnnotations;

namespace snap_sack_ecommerce_.Models;

public class Payment
{
    [Key]
    public int PaymentId { get; set; }
    public int OrderId { get; set; }
    public Order? Order { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = "Pending";
    public decimal Amount { get; set; }
    public string? TransactionReference { get; set; }
    public DateTime? PaymentDate { get; set; }
    public ICollection<PaymentStatusChange> StatusChanges { get; set; } = new List<PaymentStatusChange>();
}
