using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace snap_sack_ecommerce_.Models
{
    public class CartItem
    {
        [Key]
        public int CartItemId {get;set;}
        public int CartId {get;set;}
        [ForeignKey(nameof(CartId))]
        public Cart? Cart {get;set;}
        public int ProductId {get;set;}
        [ForeignKey(nameof(ProductId))]
        public Product? Product {get;set;}
        public int Quantity {get;set;}
        public DateTime? AddedAt {get;set;}
    }
}