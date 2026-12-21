using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Repositories;

namespace MovieRental.Services;

public class GenreService : IGenreService
{
    private readonly IGenericRepository<Genre> _genres;
    private readonly IMovieRepository _movies;
    private readonly ICatalogUnitOfWork _unitOfWork;

    public GenreService(IGenericRepository<Genre> genres, IMovieRepository movies, ICatalogUnitOfWork unitOfWork)
    {
        _genres = genres;
        _movies = movies;
        _unitOfWork = unitOfWork;
    }

    public Task<List<Genre>> GetAllAsync() => _genres.Query().OrderBy(g => g.Name).ToListAsync();

    public Task<Genre?> GetByIdAsync(Guid id) => _genres.GetByIdAsync(id);

    public async Task CreateAsync(string name)
    {
        await _genres.AddAsync(new Genre { Id = Guid.NewGuid(), Name = name });
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task<OperationResult> UpdateAsync(Guid id, string name)
    {
        var genre = await _genres.GetByIdAsync(id);
        if (genre is null) return OperationResult.Fail("Genre introuvable.");

        genre.Name = name;
        await _unitOfWork.SaveChangesAsync();
        return OperationResult.Ok();
    }

    // n°8 : vrai uniquement si aucun film n'appartient au genre (Any se traduit par EXISTS).
    // Forme équivalente avec All : _movies.Query().AllAsync(m => m.GenreId != genreId)
    public async Task<bool> CanDeleteGenreAsync(Guid genreId)
        => !await _movies.Query().AnyAsync(m => m.GenreId == genreId);

    public async Task<OperationResult> DeleteAsync(Guid id)
    {
        var genre = await _genres.GetByIdAsync(id);
        if (genre is null) return OperationResult.Fail("Genre introuvable.");
        if (!await CanDeleteGenreAsync(id))
            return OperationResult.Fail("Ce genre contient des films, il ne peut pas être supprimé.");

        _genres.Remove(genre);
        await _unitOfWork.SaveChangesAsync();
        return OperationResult.Ok();
    }
}
