using System.ComponentModel.DataAnnotations;

namespace snap_sack_ecommerce_.Models;

public class OrderItem
{
    [Key]
    public int OrderItemId { get; set; }
    public int OrderId { get; set; }
    public Order? Order { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }
    // Snapshot of the product price when the order was placed.
    public decimal UnitPrice { get; set; }
    public decimal SubTotal { get; set; }
}
