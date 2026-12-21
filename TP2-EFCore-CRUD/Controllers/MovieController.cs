using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using Tp2MovieApp.Data;
using Tp2MovieApp.Models;
using Tp2MovieApp.Services;
using Tp2MovieApp.ViewModels;

namespace Tp2MovieApp.Controllers;

public class MovieController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly ReviewService _reviews;

    public MovieController(ApplicationDbContext db, ReviewService reviews)
    {
        _db = db;
        _reviews = reviews;
    }

    // Liste avec tri dynamique et pagination
    public async Task<IActionResult> Index(string sortOrder = "name", int page = 1, int pageSize = 5)
    {
        pageSize = Math.Clamp(pageSize, 1, 50);

        IQueryable<Movie> query = _db.Movies.AsNoTracking().Include(m => m.Genre);
        query = sortOrder switch
        {
            "name_desc" => query.OrderByDescending(m => m.Name).ThenBy(m => m.Id),
            "genre" => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name).ThenBy(m => m.Id),
            "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name).ThenBy(m => m.Id),
            _ => query.OrderBy(m => m.Name).ThenBy(m => m.Id)
        };

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        // Skip / Take => OFFSET / FETCH en SQL : seule la page demandée est chargée
        var movies = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        return View(new MovieIndexViewModel
        {
            Movies = movies,
            SortOrder = sortOrder,
            Page = page,
            PageSize = pageSize,
            TotalPages = totalPages
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var movie = await FindWithGenreAsync(id);
        if (movie is null) return NotFound();

        var viewModel = new MovieDetailsViewModel { Movie = movie };
        try
        {
            viewModel.Reviews = await _reviews.GetByMovieAsync(id);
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

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
    {
        if (!ModelState.IsValid)
        {
            await LoadGenresAsync(movie.GenreId);
            return View(movie);
        }

        _db.Movies.Add(movie);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var movie = await _db.Movies.FindAsync(id);
        if (movie is null) return NotFound();

        await LoadGenresAsync(movie.GenreId);
        return View(movie);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId,IsAvailable")] Movie movie)
    {
        if (id != movie.Id) return NotFound();
        if (!ModelState.IsValid)
        {
            await LoadGenresAsync(movie.GenreId);
            return View(movie);
        }

        var existing = await _db.Movies.FindAsync(id);
        if (existing is null) return NotFound();

        // Entité suivie : l'UPDATE ne porte que sur les colonnes modifiées
        existing.Name = movie.Name;
        existing.GenreId = movie.GenreId;
        existing.IsAvailable = movie.IsAvailable;
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // Page de confirmation
    public async Task<IActionResult> Delete(int id)
    {
        var movie = await FindWithGenreAsync(id);
        return movie is null ? NotFound() : View(movie);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var movie = await _db.Movies.FindAsync(id);
        if (movie is not null)
        {
            _db.Movies.Remove(movie);
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(int movieId, int rating, string? comment, string? tags)
    {
        if (!await _db.Movies.AnyAsync(m => m.Id == movieId)) return NotFound();
        if (rating is < 1 or > 5)
        {
            TempData["Error"] = "La note doit être entre 1 et 5.";
            return RedirectToAction(nameof(Details), new { id = movieId });
        }

        try
        {
            await _reviews.AddAsync(new Review
            {
                MovieId = movieId,
                Rating = rating,
                Comment = comment,
                Tags = tags?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList()
            });
        }
        catch (Exception ex) when (ex is MongoException or TimeoutException)
        {
            TempData["Error"] = "Le service d'avis est indisponible.";
        }
        return RedirectToAction(nameof(Details), new { id = movieId });
    }

    private Task<Movie?> FindWithGenreAsync(int id)
        => _db.Movies.AsNoTracking().Include(m => m.Genre).FirstOrDefaultAsync(m => m.Id == id);

    private async Task LoadGenresAsync(int? selected = null)
    {
        var genres = await _db.Genres.AsNoTracking().OrderBy(g => g.Name).ToListAsync();
        ViewBag.Genres = new SelectList(genres, "Id", "Name", selected);
    }
}
