using Microsoft.EntityFrameworkCore;
using MovieRental.Data;
using MovieRental.Models;

namespace MovieRental.Repositories;

public class MovieRepository : CatalogRepository<Movie>, IMovieRepository
{
    public MovieRepository(CatalogDbContext context) : base(context) { }

    public Task<List<Movie>> GetByGenreAsync(Guid genreId)
        => Query().Include(m => m.Genre).Where(m => m.GenreId == genreId).ToListAsync();

    public Task<List<Movie>> GetAvailableAsync()
        => Query().Include(m => m.Genre).Where(m => m.IsAvailable).ToListAsync();
}
