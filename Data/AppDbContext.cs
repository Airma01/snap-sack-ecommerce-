using Microsoft.EntityFrameworkCore;
using snap_sack_ecommerce_.Models;

namespace snap_sack_ecommerce_.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options){
            
        }

        public DbSet<ApplicationUser> ApplicationUsers {get;set;}
        public DbSet<Address> Addresses {get;set;}
        public DbSet<Cart> Carts {get;set;}
    }
}