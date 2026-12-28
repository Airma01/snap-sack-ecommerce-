using System.ComponentModel.DataAnnotations;

namespace snap_sack_ecommerce_.Models
{
    public class ApplicationUser
    {
        [Key]
        public int UserId {get;set;}
        [Required]
        public string FirstName {get;set;} = string.Empty;
        [Required]
        public string LastName {get;set;} = string.Empty;
        [Required]
        public string Gmail {get;set;} = string.Empty;
        [Required]
        public string HashPassword {get;set;} = string.Empty;
        public DateTime CreatedAt {get;set;} = DateTime.UtcNow;
        public string Role {get;set;} = string.Empty;

        public List<Cart> Cart {get;set;} = new List<Cart>();
        public List<Address> Addresse {get;set;} = new List<Address>();
        public List<Order> Order {get;set;} = new List<Order>();
        public List<Review> Review {get;set;} = new List<Review>();

        
    }
}