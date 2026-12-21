using MongoDB.Driver;
using Tp2MovieApp.Models;

namespace Tp2MovieApp.Services;

// Accès aux avis stockés dans MongoDB
public class ReviewService
{
    private readonly IMongoCollection<Review> _reviews;

    public ReviewService(IMongoDatabase database)
        => _reviews = database.GetCollection<Review>("reviews");

    public Task<List<Review>> GetByMovieAsync(int movieId)
        => _reviews.Find(r => r.MovieId == movieId).ToListAsync();

    public Task AddAsync(Review review) => _reviews.InsertOneAsync(review);
}
