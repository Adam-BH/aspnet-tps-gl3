using MovieRental.Models;

namespace MovieRental.Services;

public interface IGenreService
{
    Task<List<Genre>> GetAllAsync();
    Task<Genre?> GetByIdAsync(Guid id);
    Task CreateAsync(string name);
    Task<OperationResult> UpdateAsync(Guid id, string name);
    Task<bool> CanDeleteGenreAsync(Guid genreId);   // n°8
    Task<OperationResult> DeleteAsync(Guid id);
}
