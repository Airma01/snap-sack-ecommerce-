using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace snap_sack_ecommerce_.Models
{
    public class Order
    {
        [Key]
        public int OrderId {get;set;}
        public int UserId {get;set;}
        [ForeignKey(nameof(UserId))]
        public ApplicationUser? ApplicationUser {get;set;}
        public DateTime OrderDate {get;set;}
        public decimal TotalAmount {get;set;}
        public string Status {get;set;} = "pending";
        public DateTime UpatedAt {get;set;}

        public List<OrderItem> OrderItem {get;set;} = new List<OrderItem>();
        public List<Payment> Payment {get;set;} = new List<Payment>();

    }
}