using LumiereCinema.API.Models;
using LumiereCinema.API.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;

namespace LumiereCinema.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BookingsController : ControllerBase
    {
        private readonly MongoDbService _mongoDb;

        public BookingsController(MongoDbService mongoDb)
        {
            _mongoDb = mongoDb;
        }

        [HttpGet("{code}")]
        public async Task<ActionResult<Booking>> GetByCode(string code)
        {
            var booking = await _mongoDb.Bookings
                .Find(b => b.BookingCode == code)
                .FirstOrDefaultAsync();

            return booking == null ? NotFound("No booking exists with the given booking code.") : Ok(booking);
        }

        [HttpPost]
        public async Task<ActionResult<Booking>> Create(CreateBookingRequest request)
        {
            if (!ObjectId.TryParse(request.SessionId, out _))
                return BadRequest("Invalid session ID format.");

            if (string.IsNullOrWhiteSpace(request.CustomerEmail) || !request.CustomerEmail.Contains("@"))
                return BadRequest("Invalid email given.");

            if (request.Quantity < 1 || request.Quantity > 10)
                return BadRequest("Only allowed to make between one and ten bookings per operation.");

            var filter = Builders<Session>.Filter.And(
                Builders<Session>.Filter.Eq(s => s.Id, request.SessionId),
                Builders<Session>.Filter.Gte(s => s.AvailableSeats, request.Quantity));

            var update = Builders<Session>.Update.Inc(s => s.AvailableSeats, -request.Quantity);

            var updateResult = await _mongoDb.Sessions.UpdateOneAsync(filter, update);

            if (updateResult.ModifiedCount == 0)
            {
                var sessionExists = await _mongoDb.Sessions
                    .Find(s => s.Id == request.SessionId)
                    .AnyAsync();

                if (!sessionExists)
                    return NotFound("La sesión indicada no existe.");

                return Conflict("No hay suficientes entradas disponibles para esta sesión.");
            }

            var booking = new Booking
            {
                SessionId = request.SessionId,
                CustomerEmail = request.CustomerEmail,
                Quantity = request.Quantity,
                BookingCode = $"LUM-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
                CreatedAt = DateTime.UtcNow
            };

            await _mongoDb.Bookings.InsertOneAsync(booking);

            return CreatedAtAction(nameof(GetByCode), new { code = booking.BookingCode }, booking);
        }

    }
}


public record CreateBookingRequest(string SessionId, string CustomerEmail, int Quantity);