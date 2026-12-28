using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace snap_sack_ecommerce_.Models
{
    public class Payment
    {
        [Key]
        public int PaymentID {get;set;}
        public int OrderId {get;set;}
        [ForeignKey(nameof(OrderId))]
        public Order? Order {get;set;}
        public string PaymentMethod {get;set;} = string.Empty;
        public string PaymentStatus {get;set;} = string.Empty;
        public string? TransactionReference {get;set;} = string.Empty;
        public  DateTime? PaymentDate {get;set;}
    }
}