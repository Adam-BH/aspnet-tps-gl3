using Tp2MovieApp.Models;

namespace Tp2MovieApp.ViewModels;

public class MovieIndexViewModel
{
    public List<Movie> Movies { get; set; } = new();
    public string SortOrder { get; set; } = "name";
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }

    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
}
