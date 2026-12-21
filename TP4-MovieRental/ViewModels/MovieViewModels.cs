using System.ComponentModel.DataAnnotations;
using MovieRental.Models;

namespace MovieRental.ViewModels;

public class MovieListItemVm
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string GenreName { get; set; } = "";
    public bool IsAvailable { get; set; }
}

public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int PageNumber { get; set; }
    public int TotalPages { get; set; }
}

public class MovieIndexVm
{
    public List<MovieListItemVm> Movies { get; set; } = new();
    public string? Keyword { get; set; }
    public Guid? GenreId { get; set; }
    public bool OnlyAvailable { get; set; }
}

public class MovieByGenreVm
{
    public Genre Genre { get; set; } = new();
    public PagedResult<MovieListItemVm> Page { get; set; } = new();
    public string SortOrder { get; set; } = "name";
}

public class MovieFormVm
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom du film est obligatoire.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Le nom doit contenir entre 2 et 100 caractères.")]
    [Display(Name = "Nom")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Veuillez choisir un genre.")]
    [Display(Name = "Genre")]
    public Guid? GenreId { get; set; }
}

public class MovieDetailsVm
{
    public Movie Movie { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();
    public double? AverageRating { get; set; }
    public bool ReviewsAvailable { get; set; } = true;
}

public class ReviewFormVm
{
    public int MovieId { get; set; }

    [Range(1, 5, ErrorMessage = "La note doit être entre 1 et 5.")]
    public int Rating { get; set; } = 5;

    public string? Comment { get; set; }
    public string? Tags { get; set; }
    public bool Spoiler { get; set; }
    public string? Language { get; set; }
}
