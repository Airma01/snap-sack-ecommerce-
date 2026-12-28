using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace snap_sack_ecommerce_.Models
{
    public class Address
    {
        [Key]
        public int AddressId {get;set;}
        public int UserId {get;set;}
        [ForeignKey(nameof(UserId))]
        public ApplicationUser? ApplicationUser {get;set;}
        [Required]
        public string City {get;set;} = string.Empty;
        public string SubCity {get;set;} = string.Empty;\
        [Required]
        public string SpecificAddress {get;set;} = string.Empty;
        public string PhoneNumber {get;set;} = string.Empty;
        public bool IsDefault {get;set;} = false;

    }
}