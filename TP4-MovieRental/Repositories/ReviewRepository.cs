using MongoDB.Driver;
using MovieRental.Models;

namespace MovieRental.Repositories;

// Accès aux avis stockés dans MongoDB
public class ReviewRepository : IReviewRepository
{
    private readonly IMongoCollection<Review> _reviews;

    public ReviewRepository(IMongoDatabase database)
        => _reviews = database.GetCollection<Review>("reviews");

    public Task<List<Review>> GetByMovieAsync(int movieId)
        => _reviews.Find(r => r.MovieId == movieId)
            .SortByDescending(r => r.CreatedAt)
            .ToListAsync();

    public Task AddAsync(Review review) => _reviews.InsertOneAsync(review);

    // Moyenne calculée par MongoDB ($match puis $group) ; null si le film n'a aucun avis
    public async Task<double?> GetAverageRatingAsync(int movieId)
    {
        var result = await _reviews.Aggregate()
            .Match(r => r.MovieId == movieId)
            .Group(r => r.MovieId, g => new { Average = g.Average(r => r.Rating) })
            .FirstOrDefaultAsync();
        return result?.Average;
    }
}
