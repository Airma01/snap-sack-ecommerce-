using System.ComponentModel.DataAnnotations;

namespace snap_sack_ecommerce_.Models;

public class CartItem
{
    [Key]
    public int CartItemId { get; set; }
    public int CartId { get; set; }
    public Cart? Cart { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }
    public DateTime? AddedAt { get; set; }
}
