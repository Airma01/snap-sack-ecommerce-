using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace snap_sack_ecommerce_.Models
{
    public class Cart
    {
        [Key]
        public int CartId {get;set;}
        public int UserId {get;set;}
        [ForeignKey(nameof(UserId))]
        public ApplicationUser? ApplicationUser {get;set;}
        public DateTime CreatedAt {get;set;} = DateTime.UtcNow;
        public DateTime UpdatedAt {get;set;}

        public List<CartItem> CartItem {get;set;} = new List<CartItem>();

    }
}