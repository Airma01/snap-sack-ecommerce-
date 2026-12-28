using System.ComponentModel.DataAnnotations;

namespace snap_sack_ecommerce_.Models;

public class Review
{
    [Key]
    public int ReviewId { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public int UserId { get; set; }
    public ApplicationUser? ApplicationUser { get; set; }
    [Range(1, 5)]
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
    public string ModerationStatus { get; set; } = "Pending";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
