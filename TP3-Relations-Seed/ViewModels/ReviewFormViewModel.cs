using System.ComponentModel.DataAnnotations;

namespace Tp3MovieApp.ViewModels;

public class ReviewFormViewModel
{
    public int MovieId { get; set; }

    [Range(1, 5, ErrorMessage = "La note doit être entre 1 et 5.")]
    public int Rating { get; set; } = 5;

    public string? Comment { get; set; }
    public string? Tags { get; set; }
    public bool Spoiler { get; set; }
    public string? Language { get; set; }
}
