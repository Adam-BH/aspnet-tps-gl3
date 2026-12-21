using Tp2MovieApp.Models;

namespace Tp2MovieApp.ViewModels;

public class MovieDetailsViewModel
{
    public Movie Movie { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();
    public bool ReviewsAvailable { get; set; } = true;
}
