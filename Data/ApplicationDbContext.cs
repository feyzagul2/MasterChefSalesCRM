using MasterChefSalesCRM.Models;
using Microsoft.EntityFrameworkCore;

namespace MasterChefSalesCRM.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Prospect> Prospects { get; set; }
        public DbSet<Business> Businesses { get; set; }
        public DbSet<ProspectInteraction> ProspectInteractions { get; set; }
        public DbSet<Customer> Customers { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<Opportunity> Opportunities { get; set; }
        public DbSet<Offer> Offers { get; set; }
        public DbSet<OfferItem> OfferItems { get; set; }
    }
}
