using Tp3MovieApp.Models;

namespace Tp3MovieApp.ViewModels;

// Film et clients (SQL Server) + avis et note moyenne (MongoDB)
public class MovieDetailsViewModel
{
    public Movie Movie { get; set; } = new();
    public List<Customer> Customers { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();
    public double? AverageRating { get; set; }
    public bool ReviewsAvailable { get; set; } = true;
}
