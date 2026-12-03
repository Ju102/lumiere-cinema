using LumiereCinema.API.Models;
using LumiereCinema.API.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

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

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

            var booking = new Booking
            {
                SessionId = request.SessionId,
                UserId = ObjectId.TryParse(userId, out _) ? userId : null,
                CustomerEmail = request.CustomerEmail,
                Quantity = request.Quantity,
                BookingCode = $"LUM-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
                CreatedAt = DateTime.UtcNow
            };

            await _mongoDb.Bookings.InsertOneAsync(booking);

            return CreatedAtAction(nameof(GetByCode), new { code = booking.BookingCode }, booking);
        }

        [Authorize]
        [HttpGet("me")]
        public async Task<ActionResult<List<UserBookingResponse>>> GetMyBookings()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

            if (string.IsNullOrWhiteSpace(userId))
                return Unauthorized();

            var bookings = await _mongoDb.Bookings
                .Find(b => b.UserId == userId)
                .SortByDescending(b => b.CreatedAt)
                .ToListAsync();

            if (bookings.Count == 0)
                return Ok(new List<UserBookingResponse>());

            // Batch loading para evitar consultas N+1
            var sessionIds = bookings.Select(b => b.SessionId).Distinct().ToList();
            var sessions = await _mongoDb.Sessions
                .Find(Builders<Session>.Filter.In(s => s.Id, sessionIds))
                .ToListAsync();
            var sessionsById = sessions.ToDictionary(s => s.Id!);

            var movieIds = sessions.Select(s => s.MovieId).Distinct().ToList();
            var movies = await _mongoDb.Movies
                .Find(Builders<Movie>.Filter.In(m => m.Id, movieIds))
                .ToListAsync();
            var moviesById = movies.ToDictionary(m => m.Id!);

            var result = bookings.Select(b =>
            {
                sessionsById.TryGetValue(b.SessionId, out var session);
                Movie? movie = null;
                if (session is not null)
                    moviesById.TryGetValue(session.MovieId, out movie);

                var unitPrice = session?.Price ?? 0m;

                return new UserBookingResponse(
                    Id: b.Id!,
                    BookingCode: b.BookingCode,
                    Quantity: b.Quantity,
                    CreatedAt: b.CreatedAt,
                    SessionStartTime: session?.StartTime,
                    RoomName: session?.RoomName ?? "Sala no disponible",
                    UnitPrice: unitPrice,
                    TotalPrice: unitPrice * b.Quantity,
                    MovieId: movie?.Id,
                    MovieTitle: movie?.Title ?? "Película no disponible",
                    PosterUrl: movie?.PosterUrl
                );
            }).ToList();

            return Ok(result);
        }

    }
}


public record CreateBookingRequest(string SessionId, string CustomerEmail, int Quantity);

public record UserBookingResponse(
    string Id,
    string BookingCode,
    int Quantity,
    DateTime CreatedAt,
    DateTime? SessionStartTime,
    string RoomName,
    decimal UnitPrice,
    decimal TotalPrice,
    string? MovieId,
    string MovieTitle,
    string? PosterUrl
);