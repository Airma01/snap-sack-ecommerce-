using System.ComponentModel.DataAnnotations;

namespace snap_sack_ecommerce_.Models
{
    public class Category
    {
        [Key]
        public int CategoryId { get; set; }
        [Required]
        public string Name { get; set; } = "";

        public string Description { get; set; } = "";

        public List<Product> Product {get;set;} = new List<Product>();
    }
}