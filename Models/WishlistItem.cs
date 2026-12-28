using System.ComponentModel.DataAnnotations;

namespace snap_sack_ecommerce_.Models;

public class WishlistItem
{
    [Key]
    public int WishlistItemId { get; set; }
    public int UserId { get; set; }
    public ApplicationUser? ApplicationUser { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}
