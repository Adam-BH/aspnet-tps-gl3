using System.ComponentModel.DataAnnotations;

namespace Tp2MovieApp.Models;

public class Movie
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire."), StringLength(100)]
    [Display(Name = "Nom")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Genre")]
    public int GenreId { get; set; }
    public Genre? Genre { get; set; }

    [Display(Name = "Disponible")]
    public bool IsAvailable { get; set; } = true;
}
