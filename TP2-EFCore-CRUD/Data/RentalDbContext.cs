using Microsoft.EntityFrameworkCore;
using Tp2MovieApp.Models;

namespace Tp2MovieApp.Data;

// Contexte de la location, sur une deuxième base de données
public class RentalDbContext : DbContext
{
    public RentalDbContext(DbContextOptions<RentalDbContext> options) : base(options) { }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Rental> Rentals => Set<Rental>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.HasDefaultSchema("rental");
}
