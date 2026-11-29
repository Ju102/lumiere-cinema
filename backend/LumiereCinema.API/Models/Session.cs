using MongoDB.Bson.Serialization.Attributes;

namespace LumiereCinema.API.Models
{
    public class Session
    {
        [BsonId]
        [BsonRepresentation(MongoDB.Bson.BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonRepresentation(MongoDB.Bson.BsonType.ObjectId)]
        public string MovieId { get; set; } = string.Empty;

        public DateTime StartTime { get; set; }
        public string RoomName { get; set; } = string.Empty;

        [BsonRepresentation(MongoDB.Bson.BsonType.Decimal128)]
        public decimal Price { get; set; }

        public int AvailableSeats { get; set; }
    }
}
