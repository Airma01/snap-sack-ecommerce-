using System.ComponentModel.DataAnnotations;

namespace snap_sack_ecommerce_.Models;

public class Cart
{
    [Key]
    public int CartId { get; set; }
    public int UserId { get; set; }
    public ApplicationUser? ApplicationUser { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
}
