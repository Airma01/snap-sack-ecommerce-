using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace snap_sack_ecommerce_.Models
{
    public class Review
    {
        [Key]
        public int ReviewId {get;set;}
        public int ProductId {get;set;}
        [ForeignKey(nameof(Product))]
        public Product? Product {get;set;}
        public int UserId {get;set;}
        [ForeignKey(nameof(UserId))]
        public ApplicationUser? ApplicationUser {get;set;}
        [Required]
        public int Rating {get;set;}
        public string Comment {get;set;} = string.Empty;
        public DateTime CreatedAt {get;set;} = DateTime.UtcNow;
    }
}