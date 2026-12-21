using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MovieRental.Models;
using MovieRental.Services;
using MovieRental.ViewModels;

namespace MovieRental.Controllers;

[Authorize]
public class MovieController : Controller
{
    private readonly IMovieService _movies;
    private readonly IGenreService _genres;

    public MovieController(IMovieService movies, IGenreService genres)
    {
        _movies = movies;
        _genres = genres;
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index(string? keyword, Guid? genreId, bool onlyAvailable = false)
    {
        await LoadGenresAsync(genreId);
        return View(new MovieIndexVm
        {
            Movies = await _movies.SearchAsync(keyword, genreId, onlyAvailable),
            Keyword = keyword,
            GenreId = genreId,
            OnlyAvailable = onlyAvailable
        });
    }

    // Films disponibles d'un genre, triés et paginés (requête n°4)
    [AllowAnonymous]
    public async Task<IActionResult> ByGenre(Guid id, string sortOrder = "name", int pageNumber = 1)
    {
        var genre = await _genres.GetByIdAsync(id);
        if (genre is null) return NotFound();

        return View(new MovieByGenreVm
        {
            Genre = genre,
            Page = await _movies.GetAvailableByGenreAsync(id, sortOrder, pageNumber, pageSize: 5),
            SortOrder = sortOrder
        });
    }

    [AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        var details = await _movies.GetDetailsAsync(id);
        return details is null ? NotFound() : View(details);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(ReviewFormVm form)
    {
        if (!ModelState.IsValid)
            TempData["Error"] = "La note doit être entre 1 et 5.";
        else
            SetMessage(await _movies.AddReviewAsync(form), "Merci pour votre avis.");
        return RedirectToAction(nameof(Details), new { id = form.MovieId });
    }

    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Create()
    {
        await LoadGenresAsync();
        return View(new MovieFormVm());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Create(MovieFormVm form)
    {
        if (!await ValidateFormAsync(form)) return View(form);

        await _movies.CreateAsync(form);
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Edit(int id)
    {
        var movie = await _movies.GetByIdAsync(id);
        if (movie is null) return NotFound();

        await LoadGenresAsync(movie.GenreId);
        return View(new MovieFormVm { Id = movie.Id, Name = movie.Name, GenreId = movie.GenreId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Edit(int id, MovieFormVm form)
    {
        if (id != form.Id) return NotFound();
        if (!await ValidateFormAsync(form)) return View(form);

        SetMessage(await _movies.UpdateAsync(form), "Film modifié.");
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var movie = await _movies.GetByIdAsync(id);
        return movie is null ? NotFound() : View(movie);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        SetMessage(await _movies.DeleteAsync(id), "Film supprimé.");
        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> ValidateFormAsync(MovieFormVm form)
    {
        if (form.GenreId is Guid genreId && await _genres.GetByIdAsync(genreId) is null)
            ModelState.AddModelError(nameof(form.GenreId), "Ce genre n'existe pas.");
        if (ModelState.IsValid) return true;

        await LoadGenresAsync(form.GenreId);
        return false;
    }

    private async Task LoadGenresAsync(Guid? selected = null)
        => ViewBag.Genres = new SelectList(await _genres.GetAllAsync(), "Id", "Name", selected);

    private void SetMessage(OperationResult result, string success)
    {
        if (result.Success) TempData["Success"] = success;
        else TempData["Error"] = result.Error;
    }
}
