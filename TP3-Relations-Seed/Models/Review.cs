using System.ComponentModel.DataAnnotations;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Tp3MovieApp.Models;

// Document MongoDB : les champs optionnels ne sont pas écrits quand ils sont vides,
// deux avis peuvent donc avoir une structure différente
[BsonIgnoreExtraElements]
public class Review
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public int MovieId { get; set; }

    [Range(1, 5, ErrorMessage = "La note doit être entre 1 et 5.")]
    [Display(Name = "Note (1 à 5)")]
    public int Rating { get; set; } = 5;

    [BsonIgnoreIfNull]
    [Display(Name = "Commentaire")]
    public string? Comment { get; set; }

    [BsonIgnoreIfNull]
    public List<string>? Tags { get; set; }

    [BsonIgnoreIfNull]
    public bool? Spoiler { get; set; }

    [BsonIgnoreIfNull]
    [Display(Name = "Langue")]
    public string? Language { get; set; }

    public DateTime CreatedAt { get; set; }
}
