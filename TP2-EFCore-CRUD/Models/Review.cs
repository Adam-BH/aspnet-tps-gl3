using System.ComponentModel.DataAnnotations;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Tp2MovieApp.Models;

// Document MongoDB : la structure peut varier d'un avis à l'autre
public class Review
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public int MovieId { get; set; }

    [Range(1, 5, ErrorMessage = "La note doit être entre 1 et 5.")]
    public int Rating { get; set; }

    [BsonIgnoreIfNull]
    public string? Comment { get; set; }

    [BsonIgnoreIfNull]
    public List<string>? Tags { get; set; }
}
