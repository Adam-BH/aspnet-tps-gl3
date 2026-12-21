using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public class RentalService : IRentalService
{
    private const string UnknownTitle = "Film supprimé";

    private readonly IMovieRepository _movies;
    private readonly IGenericRepository<Rental> _rentals;
    private readonly IGenericRepository<Customer> _customers;
    private readonly ICatalogUnitOfWork _catalogUnitOfWork;
    private readonly IRentalUnitOfWork _rentalUnitOfWork;
    private readonly ILogger<RentalService> _logger;

    public RentalService(IMovieRepository movies, IGenericRepository<Rental> rentals,
        IGenericRepository<Customer> customers, ICatalogUnitOfWork catalogUnitOfWork,
        IRentalUnitOfWork rentalUnitOfWork, ILogger<RentalService> logger)
    {
        _movies = movies;
        _rentals = rentals;
        _customers = customers;
        _catalogUnitOfWork = catalogUnitOfWork;
        _rentalUnitOfWork = rentalUnitOfWork;
        _logger = logger;
    }

    public async Task<OperationResult> RentAsync(int movieId, int customerId)
    {
        var movie = await _movies.GetByIdAsync(movieId);
        if (movie is null) return OperationResult.Fail("Film introuvable.");
        if (!movie.IsAvailable) return OperationResult.Fail("Ce film n'est pas disponible.");

        // 1. Réserver le film (catalogue)
        movie.IsAvailable = false;
        try
        {
            await _catalogUnitOfWork.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // Q10 : un autre client a loué le film entre la lecture et l'écriture
            return OperationResult.Fail("Ce film vient d'être loué par un autre client.");
        }

        // 2. Créer la location (autre base, donc pas de transaction commune)
        try
        {
            await _rentals.AddAsync(new Rental
            {
                MovieId = movieId,
                CustomerId = customerId,
                RentedAt = DateTime.UtcNow
            });
            await _rentalUnitOfWork.SaveChangesAsync();
            return OperationResult.Ok();
        }
        catch (Exception ex)
        {
            // 3. Compensation : la location a échoué, on rend le film disponible
            _logger.LogError(ex, "Échec de la location du film {MovieId}, compensation.", movieId);
            movie.IsAvailable = true;
            await _catalogUnitOfWork.SaveChangesAsync();
            return OperationResult.Fail("La location a échoué, veuillez réessayer.");
        }
    }

    // I.6 : toutes les locations d'un client
    public async Task<List<RentalHistoryVm>> GetRentalHistoryAsync(int customerId)
    {
        var rentals = await _rentals.Query()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .ToListAsync();
        return await WithTitlesAsync(rentals);
    }

    // Q11 : le filtre sur customerId empêche de lire la location d'un autre client
    public async Task<RentalHistoryVm?> GetRentalDetailsAsync(int rentalId, int customerId)
    {
        var rentals = await _rentals.FindAsync(r => r.Id == rentalId && r.CustomerId == customerId);
        return (await WithTitlesAsync(rentals)).FirstOrDefault();
    }

    // n°9 : les n dernières locations d'un client
    public async Task<List<RentalHistoryVm>> GetLastRentalsAsync(int customerId, int n)
    {
        var rentals = await _rentals.Query()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .Take(n)
            .ToListAsync();
        return await WithTitlesAsync(rentals);
    }

    // n°10 : les films les plus loués
    public async Task<List<MostRentedVm>> GetMostRentedMoviesAsync(int top)
    {
        var counts = await _rentals.Query()
            .GroupBy(r => r.MovieId)
            .Select(g => new { MovieId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.MovieId)
            .Take(top)
            .ToListAsync();

        var titles = await GetTitlesAsync(counts.Select(x => x.MovieId));
        return counts
            .Select(x => new MostRentedVm
            {
                Title = titles.GetValueOrDefault(x.MovieId, UnknownTitle),
                RentalCount = x.Count
            })
            .ToList();
    }

    // n°12 : nombre moyen de locations par client (les clients sans location comptent pour 0).
    // La moyenne est calculée en C# : SQL Server refuse AVG sur une sous-requête COUNT.
    public async Task<double> GetAverageRentalsPerCustomerAsync()
    {
        var counts = await _customers.Query().Select(c => c.Rentals.Count()).ToListAsync();
        return counts.Count == 0 ? 0 : counts.Average();
    }

    // Q4 : une seule requête pour tous les titres (WHERE Id IN ...), pas une requête par location (N+1)
    private async Task<List<RentalHistoryVm>> WithTitlesAsync(List<Rental> rentals)
    {
        var titles = await GetTitlesAsync(rentals.Select(r => r.MovieId));
        return rentals
            .Select(r => new RentalHistoryVm
            {
                RentalId = r.Id,
                MovieTitle = titles.GetValueOrDefault(r.MovieId, UnknownTitle),
                RentedAt = r.RentedAt
            })
            .ToList();
    }

    private Task<Dictionary<int, string>> GetTitlesAsync(IEnumerable<int> movieIds)
    {
        var ids = movieIds.Distinct().ToList();
        return _movies.Query()
            .Where(m => ids.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.Name);
    }
}
