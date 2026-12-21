using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieRental.Models;
using MovieRental.Services;
using MovieRental.ViewModels;

namespace MovieRental.Controllers;

// Requêtes LINQ avancées (I.5) et SQL généré
[Authorize(Roles = Roles.Admin)]
public class StatsController : Controller
{
    private readonly IMovieService _movies;
    private readonly IRentalService _rentals;

    public StatsController(IMovieService movies, IRentalService rentals)
    {
        _movies = movies;
        _rentals = rentals;
    }

    public async Task<IActionResult> Index()
        => View(new StatsVm
        {
            MoviesByGenre = await _movies.GetMovieCountByGenreAsync(),
            MostRented = await _rentals.GetMostRentedMoviesAsync(5),
            NeverRented = await _movies.GetNeverRentedMoviesAsync(),
            AverageRentalsPerCustomer = await _rentals.GetAverageRentalsPerCustomerAsync()
        });

    // GET /Stats/Sql : SQL de la requête n°4, bonne version et version avec ToList() trop tôt
    public IActionResult Sql()
    {
        var scienceFiction = Guid.Parse("3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c");
        return Content(
            "--- Requête n°4 (Skip/Take traduits en OFFSET/FETCH) ---\n"
            + _movies.GetAvailableByGenreSql(scienceFiction, "name", pageNumber: 1, pageSize: 5)
            + "\n\n--- ToList() trop tôt (toute la table est chargée) ---\n"
            + _movies.GetAvailableByGenreTooEarlySql());
    }
}
