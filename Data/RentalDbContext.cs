using AspCoreCinemaTP123.Models;
using Microsoft.EntityFrameworkCore;

namespace AspCoreCinemaTP123.Data
{
    // contexte des locations (abonnements, clients, locations), dans une autre base
    public class RentalDbContext : DbContext
    {
        public RentalDbContext(DbContextOptions<RentalDbContext> options) : base(options) { }

        public DbSet<MembershipType> MembershipTypes => Set<MembershipType>();
        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<Rental> Rentals => Set<Rental>();

        protected override void OnModelCreating(ModelBuilder mb)
        {
            // les tables sont créées dans le schéma rental
            mb.HasDefaultSchema("rental");

            // Restrict : on ne peut pas supprimer un abonnement utilisé par des clients
            mb.Entity<Customer>()
                .HasOne(c => c.MembershipType)
                .WithMany()
                .HasForeignKey(c => c.MembershipTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            // Restrict : on ne peut pas supprimer un client qui a des locations
            mb.Entity<Rental>()
                .HasOne(r => r.Customer)
                .WithMany(c => c.Rentals)
                .HasForeignKey(r => r.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            // ----- SEED : abonnements et clients -----
            // on met MembershipTypeId et pas MembershipType
            mb.Entity<MembershipType>().HasData(
                new MembershipType { Id = 1, Name = "Standard", DiscountPercent = 0 },
                new MembershipType { Id = 2, Name = "Premium",  DiscountPercent = 10 },
                new MembershipType { Id = 3, Name = "Gold",     DiscountPercent = 20 });

            mb.Entity<Customer>().HasData(
                new Customer { Id = 1, Name = "Amal Ben Salah",   Email = "amal@example.com",    MembershipTypeId = 2 },
                new Customer { Id = 2, Name = "Youssef Trabelsi", Email = "youssef@example.com", MembershipTypeId = 1 });
        }
    }
}
