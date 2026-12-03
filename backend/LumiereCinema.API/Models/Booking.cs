using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace LumiereCinema.API.Models
{
    public class Booking
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonRepresentation(BsonType.ObjectId)]
        public string SessionId { get; set; }

        [BsonRepresentation(BsonType.ObjectId)]
        public string? UserId { get; set; }

        public string CustomerEmail { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public string BookingCode { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
