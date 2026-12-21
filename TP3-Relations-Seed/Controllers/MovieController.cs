using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using Tp3MovieApp.Data;
using Tp3MovieApp.Models;
using Tp3MovieApp.Services;
using Tp3MovieApp.ViewModels;

namespace Tp3MovieApp.Controllers;

public class MovieController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly RentalDbContext _rentalDb;
    private readonly RentalService _rentals;
    private readonly ReviewService _reviews;

    public MovieController(ApplicationDbContext db, RentalDbContext rentalDb,
        RentalService rentals, ReviewService reviews)
    {
        _db = db;
        _rentalDb = rentalDb;
        _rentals = rentals;
        _reviews = reviews;
    }

    public async Task<IActionResult> Index()
        => View(await _db.Movies.AsNoTracking().Include(m => m.Genre).OrderBy(m => m.Name).ToListAsync());

    public async Task<IActionResult> Details(int id)
    {
        // SQL Server : le film et la liste des clients (pour le formulaire de location)
        var movie = await _db.Movies.AsNoTracking().Include(m => m.Genre).FirstOrDefaultAsync(m => m.Id == id);
        if (movie is null) return NotFound();

        var viewModel = new MovieDetailsViewModel
        {
            Movie = movie,
            Customers = await _rentalDb.Customers.AsNoTracking().OrderBy(c => c.Name).ToListAsync()
        };

        // MongoDB : les avis et la note moyenne
        try
        {
            viewModel.Reviews = await _reviews.GetByMovieAsync(id);
            viewModel.AverageRating = await _reviews.GetAverageRatingAsync(id);
        }
        catch (Exception ex) when (ex is MongoException or TimeoutException)
        {
            // Le catalogue reste consultable même si MongoDB est arrêté
            viewModel.ReviewsAvailable = false;
        }
        return View(viewModel);
    }

    public async Task<IActionResult> Create()
    {
        await LoadGenresAsync();
        return View();
    }

    // IsAvailable n'est pas dans [Bind] : il vaut toujours true à la création
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
    {
        if (ModelState.IsValid && !await _db.Genres.AnyAsync(g => g.Id == movie.GenreId))
            ModelState.AddModelError(nameof(Movie.GenreId), "Veuillez choisir un genre.");

        if (!ModelState.IsValid)
        {
            await LoadGenresAsync(movie.GenreId);
            return View(movie);
        }

        movie.IsAvailable = true;
        _db.Movies.Add(movie);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rent(int id, int customerId)
    {
        var result = await _rentals.RentAsync(id, customerId);
        if (result.Success)
            TempData["Success"] = "Film loué avec succès.";
        else
            TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(ReviewFormViewModel form)
    {
        if (!await _db.Movies.AnyAsync(m => m.Id == form.MovieId)) return NotFound();
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "La note doit être entre 1 et 5.";
            return RedirectToAction(nameof(Details), new { id = form.MovieId });
        }

        var tags = form.Tags?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        try
        {
            // Un champ laissé vide n'est pas enregistré dans le document
            await _reviews.AddAsync(new Review
            {
                MovieId = form.MovieId,
                Rating = form.Rating,
                Comment = form.Comment,
                Tags = tags is { Count: > 0 } ? tags : null,
                Spoiler = form.Spoiler ? true : null,
                Language = form.Language,
                CreatedAt = DateTime.UtcNow
            });
        }
        catch (Exception ex) when (ex is MongoException or TimeoutException)
        {
            TempData["Error"] = "Le service d'avis est indisponible.";
        }
        return RedirectToAction(nameof(Details), new { id = form.MovieId });
    }

    private async Task LoadGenresAsync(Guid? selected = null)
    {
        var genres = await _db.Genres.AsNoTracking().OrderBy(g => g.Name).ToListAsync();
        ViewBag.Genres = new SelectList(genres, "Id", "Name", selected);
    }
}
