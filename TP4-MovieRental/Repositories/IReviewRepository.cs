using MovieRental.Models;

namespace MovieRental.Repositories;

// N'hérite pas d'IGenericRepository<T> : MongoDB n'a ni DbContext ni suivi des modifications (Q3)
public interface IReviewRepository
{
    Task<List<Review>> GetByMovieAsync(int movieId);
    Task<double?> GetAverageRatingAsync(int movieId);
    Task AddAsync(Review review);
}
