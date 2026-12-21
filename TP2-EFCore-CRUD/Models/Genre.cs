using System.ComponentModel.DataAnnotations;

namespace Tp2MovieApp.Models;

public class Genre
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire."), StringLength(50)]
    [Display(Name = "Nom")]
    public string Name { get; set; } = string.Empty;

    public ICollection<Movie> Movies { get; set; } = new List<Movie>();
}
