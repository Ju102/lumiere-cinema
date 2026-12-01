using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace LumiereCinema.API.Models
{
    public class Movie
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Synopsis { get; set; } = string.Empty;

        public int DurationMinutes { get; set; }

        public string Genre { get; set; } = string.Empty;

        public string PosterUrl { get; set; } = string.Empty;
    }
}
