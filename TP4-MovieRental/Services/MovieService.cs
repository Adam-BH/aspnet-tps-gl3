using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public class MovieService : IMovieService
{
    private readonly IMovieRepository _movies;
    private readonly IGenericRepository<Genre> _genres;
    private readonly IGenericRepository<Rental> _rentals;
    private readonly IReviewRepository _reviews;
    private readonly ICatalogUnitOfWork _unitOfWork;

    public MovieService(IMovieRepository movies, IGenericRepository<Genre> genres,
        IGenericRepository<Rental> rentals, IReviewRepository reviews, ICatalogUnitOfWork unitOfWork)
    {
        _movies = movies;
        _genres = genres;
        _rentals = rentals;
        _reviews = reviews;
        _unitOfWork = unitOfWork;
    }

    // n°1 : films d'un genre choisi par l'utilisateur
    public Task<List<MovieListItemVm>> GetByGenreNameAsync(string genreName)
        => ToListItems(_movies.Query()
                .Where(m => m.Genre!.Name == genreName)
                .OrderBy(m => m.Name))
            .ToListAsync();

    // n°2 : tous les films par nom, puis par genre
    public Task<List<MovieListItemVm>> GetAllOrderedAsync()
        => ToListItems(_movies.Query()
                .OrderBy(m => m.Name)
                .ThenBy(m => m.Genre!.Name))
            .ToListAsync();

    // n°3 : films par GenreId
    public Task<List<Movie>> GetByGenreIdAsync(Guid genreId) => _movies.GetByGenreAsync(genreId);

    // n°4 : films disponibles d'un genre, avec tri et pagination
    public async Task<PagedResult<MovieListItemVm>> GetAvailableByGenreAsync(
        Guid genreId, string sortOrder, int pageNumber, int pageSize)
    {
        pageSize = Math.Clamp(pageSize, 1, 50);
        var total = await _movies.Query().CountAsync(m => m.GenreId == genreId && m.IsAvailable);
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        pageNumber = Math.Clamp(pageNumber, 1, totalPages);

        return new PagedResult<MovieListItemVm>
        {
            Items = await AvailableByGenreQuery(genreId, sortOrder, pageNumber, pageSize).ToListAsync(),
            PageNumber = pageNumber,
            TotalPages = totalPages
        };
    }

    private IQueryable<MovieListItemVm> AvailableByGenreQuery(
        Guid genreId, string sortOrder, int pageNumber, int pageSize)
    {
        var query = _movies.Query().Where(m => m.GenreId == genreId && m.IsAvailable);

        query = sortOrder == "name_desc"
            ? query.OrderByDescending(m => m.Name).ThenBy(m => m.Id)
            : query.OrderBy(m => m.Name).ThenBy(m => m.Id);

        return ToListItems(query.Skip((pageNumber - 1) * pageSize).Take(pageSize));
    }

    // SQL de la requête n°4 (compte rendu)
    public string GetAvailableByGenreSql(Guid genreId, string sortOrder, int pageNumber, int pageSize)
        => AvailableByGenreQuery(genreId, sortOrder, pageNumber, pageSize).ToQueryString();

    // Version volontairement mauvaise (compte rendu) : avec
    //   _movies.Query().ToList().Where(...).OrderBy(...).Skip(...).Take(...)
    // seule la partie placée avant ToList() devient du SQL, le reste s'exécute en mémoire.
    public string GetAvailableByGenreTooEarlySql() => _movies.Query().ToQueryString();

    // n°5 : projection, seules les colonnes utiles sont lues
    public Task<List<MovieListItemVm>> GetMovieListAsync()
        => ToListItems(_movies.Query().OrderBy(m => m.Name)).ToListAsync();

    // n°6 : nombre de films par genre, y compris les genres sans film
    public async Task<List<GenreCountVm>> GetMovieCountByGenreAsync()
    {
        var counts = await _movies.Query()
            .GroupBy(m => m.GenreId)
            .Select(g => new { GenreId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.GenreId, x => x.Count);

        // Un genre sans film n'apparaît pas dans le GROUP BY : on repart de la liste des genres
        var genres = await _genres.GetAllAsync();
        return genres
            .Select(g => new GenreCountVm
            {
                GenreName = g.Name,
                MovieCount = counts.GetValueOrDefault(g.Id)
            })
            .OrderByDescending(x => x.MovieCount)
            .ThenBy(x => x.GenreName)
            .ToList();
    }

    // n°7 : les filtres sont ajoutés à l'IQueryable, une seule requête SQL est exécutée à la fin
    public Task<List<MovieListItemVm>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable)
    {
        var query = _movies.Query();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var lowered = keyword.Trim().ToLower();
            query = query.Where(m => m.Name.ToLower().Contains(lowered));
        }
        if (genreId is not null)
            query = query.Where(m => m.GenreId == genreId);
        if (onlyAvailable)
            query = query.Where(m => m.IsAvailable);

        return ToListItems(query.OrderBy(m => m.Name)).ToListAsync();
    }

    // n°11 : films jamais loués. Les deux tables sont dans deux bases : deux requêtes
    public async Task<List<MovieListItemVm>> GetNeverRentedMoviesAsync()
    {
        var rentedIds = await _rentals.Query().Select(r => r.MovieId).Distinct().ToListAsync();

        return await ToListItems(_movies.Query()
                .Where(m => !rentedIds.Contains(m.Id))
                .OrderBy(m => m.Name))
            .ToListAsync();
    }

    public async Task<MovieDetailsVm?> GetDetailsAsync(int id)
    {
        var movie = await _movies.Query().Include(m => m.Genre).FirstOrDefaultAsync(m => m.Id == id);
        if (movie is null) return null;

        var details = new MovieDetailsVm { Movie = movie };
        try
        {
            details.Reviews = await _reviews.GetByMovieAsync(id);
            details.AverageRating = await _reviews.GetAverageRatingAsync(id);
        }
        catch (Exception ex) when (ex is MongoException or TimeoutException)
        {
            // Le catalogue reste consultable même si MongoDB est arrêté
            details.ReviewsAvailable = false;
        }
        return details;
    }

    public Task<Movie?> GetByIdAsync(int id) => _movies.GetByIdAsync(id);

    public async Task CreateAsync(MovieFormVm form)
    {
        await _movies.AddAsync(new Movie
        {
            Name = form.Name,
            GenreId = form.GenreId!.Value,
            IsAvailable = true
        });
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task<OperationResult> UpdateAsync(MovieFormVm form)
    {
        var movie = await _movies.GetByIdAsync(form.Id);
        if (movie is null) return OperationResult.Fail("Film introuvable.");

        movie.Name = form.Name;
        movie.GenreId = form.GenreId!.Value;
        return await SaveAsync();
    }

    public async Task<OperationResult> DeleteAsync(int id)
    {
        var movie = await _movies.GetByIdAsync(id);
        if (movie is null) return OperationResult.Fail("Film introuvable.");
        if (!movie.IsAvailable) return OperationResult.Fail("Ce film est loué, il ne peut pas être supprimé.");

        _movies.Remove(movie);
        return await SaveAsync();
    }

    public async Task<OperationResult> AddReviewAsync(ReviewFormVm form)
    {
        if (!await _movies.Query().AnyAsync(m => m.Id == form.MovieId))
            return OperationResult.Fail("Film introuvable.");

        var tags = form.Tags?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        try
        {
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
            return OperationResult.Ok();
        }
        catch (Exception ex) when (ex is MongoException or TimeoutException)
        {
            return OperationResult.Fail("Le service d'avis est indisponible.");
        }
    }

    private async Task<OperationResult> SaveAsync()
    {
        try
        {
            await _unitOfWork.SaveChangesAsync();
            return OperationResult.Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            return OperationResult.Fail("Le film a été modifié entre-temps, veuillez réessayer.");
        }
    }

    private static IQueryable<MovieListItemVm> ToListItems(IQueryable<Movie> query)
        => query.Select(m => new MovieListItemVm
        {
            Id = m.Id,
            Name = m.Name,
            GenreName = m.Genre!.Name,
            IsAvailable = m.IsAvailable
        });
}
