using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace MovieRental.Models;

public class ApplicationUser : IdentityUser
{
    [StringLength(100)]
    public string City { get; set; } = "";

    // Clé logique vers Customer (RentalDbContext) : pas de contrainte de clé étrangère,
    // car SQL Server ne permet pas de FOREIGN KEY entre deux bases.
    public int? CustomerId { get; set; }
}
