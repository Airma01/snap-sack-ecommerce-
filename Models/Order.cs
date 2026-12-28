using System.ComponentModel.DataAnnotations;

namespace snap_sack_ecommerce_.Models;

public class Order
{
    [Key]
    public int OrderId { get; set; }
    public int UserId { get; set; }
    public ApplicationUser? ApplicationUser { get; set; }
    public int AddressId { get; set; }
    public Address? Address { get; set; }
    // Checkout-time copy; address book edits must not rewrite order history.
    public string? DeliveryCity { get; set; }
    public string? DeliverySubCity { get; set; }
    public string? DeliverySpecificAddress { get; set; }
    public string? DeliveryPhoneNumber { get; set; }
    public DateTime OrderDate { get; set; } = DateTime.UtcNow;
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    public Payment? Payment { get; set; }
}
