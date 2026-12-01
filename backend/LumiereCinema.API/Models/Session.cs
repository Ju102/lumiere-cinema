using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace LumiereCinema.API.Models
{
    public class Session
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonRepresentation(BsonType.ObjectId)]
        public string MovieId { get; set; } = string.Empty;

        public DateTime StartTime { get; set; }
        public string RoomName { get; set; } = string.Empty;

        [BsonRepresentation(BsonType.Decimal128)]
        public decimal Price { get; set; }

        public int AvailableSeats { get; set; }
    }
}
