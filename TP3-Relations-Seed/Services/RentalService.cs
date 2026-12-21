using Microsoft.EntityFrameworkCore;
using Tp3MovieApp.Data;
using Tp3MovieApp.Models;

namespace Tp3MovieApp.Services;

public record RentalResult(bool Success, string? Error = null);

// La location modifie deux bases : Movie.IsAvailable (catalogue) et Rental (location).
// Il n'y a pas de transaction commune : on utilise la concurrence optimiste et une compensation.
public class RentalService
{
    private readonly ApplicationDbContext _catalog;
    private readonly RentalDbContext _rental;
    private readonly ILogger<RentalService> _logger;

    public RentalService(ApplicationDbContext catalog, RentalDbContext rental, ILogger<RentalService> logger)
    {
        _catalog = catalog;
        _rental = rental;
        _logger = logger;
    }

    public async Task<RentalResult> RentAsync(int movieId, int customerId)
    {
        var movie = await _catalog.Movies.FindAsync(movieId);
        if (movie is null) return new RentalResult(false, "Film introuvable.");
        if (!movie.IsAvailable) return new RentalResult(false, "Ce film n'est pas disponible.");

        if (!await _rental.Customers.AnyAsync(c => c.Id == customerId))
            return new RentalResult(false, "Client introuvable.");

        // 1. Réserver le film dans le catalogue
        movie.IsAvailable = false;
        try
        {
            await _catalog.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // Un autre client a loué le film entre la lecture et l'écriture
            return new RentalResult(false, "Ce film vient d'être loué par un autre client.");
        }

        // 2. Enregistrer la location dans l'autre base
        try
        {
            _rental.Rentals.Add(new Rental
            {
                MovieId = movieId,
                CustomerId = customerId,
                RentedAt = DateTime.UtcNow
            });
            await _rental.SaveChangesAsync();
            return new RentalResult(true);
        }
        catch (Exception ex)
        {
            // 3. Compensation : la location a échoué, on rend le film disponible
            _logger.LogError(ex, "Échec de la location du film {MovieId}, compensation.", movieId);
            movie.IsAvailable = true;
            await _catalog.SaveChangesAsync();
            return new RentalResult(false, "La location a échoué, veuillez réessayer.");
        }
    }
}
