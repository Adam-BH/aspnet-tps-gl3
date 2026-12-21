using Microsoft.EntityFrameworkCore;
using MovieRental.Models;

namespace MovieRental.Data;

// Contexte de la location, sur une deuxième base de données
public class RentalDbContext : DbContext
{
    public RentalDbContext(DbContextOptions<RentalDbContext> options) : base(options) { }

    public DbSet<MembershipType> MembershipTypes => Set<MembershipType>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Rental> Rentals => Set<Rental>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.HasDefaultSchema("rental");

        mb.Entity<Customer>().HasIndex(c => c.UserId).IsUnique();

        // Un type d'abonnement utilisé par des clients ne peut pas être supprimé
        mb.Entity<Customer>()
            .HasOne(c => c.MembershipType)
            .WithMany()
            .HasForeignKey(c => c.MembershipTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        // On garde l'historique : un client qui a des locations ne peut pas être supprimé
        mb.Entity<Rental>()
            .HasOne(r => r.Customer)
            .WithMany(c => c.Rentals)
            .HasForeignKey(r => r.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        mb.Entity<MembershipType>().HasData(
            new MembershipType { Id = 1, Name = "Standard", DiscountPercent = 0 },
            new MembershipType { Id = 2, Name = "Premium", DiscountPercent = 10 },
            new MembershipType { Id = 3, Name = "Gold", DiscountPercent = 20 });

        mb.Entity<Customer>().HasData(
            new Customer { Id = 1, Name = "Amal Ben Salah", Email = "amal@example.com", MembershipTypeId = 2 },
            new Customer { Id = 2, Name = "Youssef Trabelsi", Email = "youssef@example.com", MembershipTypeId = 1 });
    }
}
