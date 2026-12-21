using MovieRental.Models;

namespace MovieRental.Services;

public interface ICustomerService
{
    // Renvoie l'Id du client lié au compte, en le créant s'il n'existe pas encore
    Task<int> EnsureCustomerAsync(ApplicationUser user);
}
