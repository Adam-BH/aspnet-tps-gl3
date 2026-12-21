using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public interface IMovieService
{
    // I.4
    Task<List<MovieListItemVm>> GetByGenreNameAsync(string genreName);                     // n°1
    Task<List<MovieListItemVm>> GetAllOrderedAsync();                                      // n°2
    Task<List<Movie>> GetByGenreIdAsync(Guid genreId);                                     // n°3
    Task<PagedResult<MovieListItemVm>> GetAvailableByGenreAsync(
        Guid genreId, string sortOrder, int pageNumber, int pageSize);                     // n°4
    string GetAvailableByGenreSql(Guid genreId, string sortOrder, int pageNumber, int pageSize);
    string GetAvailableByGenreTooEarlySql();

    // I.5
    Task<List<MovieListItemVm>> GetMovieListAsync();                                       // n°5
    Task<List<GenreCountVm>> GetMovieCountByGenreAsync();                                  // n°6
    Task<List<MovieListItemVm>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable); // n°7
    Task<List<MovieListItemVm>> GetNeverRentedMoviesAsync();                               // n°11

    // Avis et gestion du catalogue
    Task<MovieDetailsVm?> GetDetailsAsync(int id);
    Task<Movie?> GetByIdAsync(int id);
    Task CreateAsync(MovieFormVm form);
    Task<OperationResult> UpdateAsync(MovieFormVm form);
    Task<OperationResult> DeleteAsync(int id);
    Task<OperationResult> AddReviewAsync(ReviewFormVm form);
}
