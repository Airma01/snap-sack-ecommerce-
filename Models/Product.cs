using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace snap_sack_ecommerce_.Models
{
    public class Product
    {
        [Key]
        public int ProductId { get; set; }
        [Required]
        public string Name { get; set; } = "";

        public string Description { get; set; } = "";
        [Required]
        public decimal Price { get; set; }

        public int StockQuantity { get; set; }

        public string? ImageUrl { get; set; }

        public int CategoryId { get; set; }
        [ForeignKey(nameof(CategoryId))]
        public Category? Category { get; set; }
        public List<CartItem> CartItem {get;set;} = new List<CartItem>();
        public List<OrderItem> OrderItem {get;set;} = new List<OrderItem>();
        public List<Review> Review {get;set;} = new List<Review>();
    }
}