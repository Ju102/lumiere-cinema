using LumiereCinema.API.Models;
using LumiereCinema.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;

namespace LumiereCinema.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SessionsController : ControllerBase
    {
        private readonly MongoDbService _mongoDb;

        public SessionsController(MongoDbService mongoDb)
        {
            _mongoDb = mongoDb;
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Session>> GetById(string id)
        {
            if (!ObjectId.TryParse(id, out _))
            {
                return BadRequest("Invalid ID format.");
            }

            var session = await _mongoDb.Sessions
                .Find(s => s.Id == id)
                .FirstOrDefaultAsync();

            return session == null ? NotFound("Session was not found.") : Ok(session);
        }

        [HttpGet("/api/movies/{movieId}/sessions")]
        public async Task<ActionResult<List<Session>>> GetByMovie(string movieId)
        {
            if (!ObjectId.TryParse(movieId, out _))
            {
                return BadRequest("Invalid movie ID format.");
            }

            var sessions = await _mongoDb.Sessions
                .Find(s => s.MovieId == movieId)
                .SortBy(s => s.StartTime)
                .ToListAsync();

            return Ok(sessions);
        }
        [Authorize(Roles = "admin")]
        [HttpPost]
        public async Task<ActionResult<Session>> Create(Session session)
        {
            if (!ObjectId.TryParse(session.MovieId, out _))
                return BadRequest("Invalid movie ID format.");

            if (string.IsNullOrWhiteSpace(session.RoomName))
                return BadRequest("El nombre de la sala es obligatorio.");

            if (session.Price <= 0)
                return BadRequest("El precio debe ser mayor que 0.");

            if (session.AvailableSeats <= 0)
                return BadRequest("El aforo disponible debe ser mayor que 0.");

            var movieExists = await _mongoDb.Movies
                .Find(m => m.Id == session.MovieId)
                .AnyAsync();

            if (!movieExists)
                return NotFound("The given movie does not exist.");

            session.Id = null;

            await _mongoDb.Sessions.InsertOneAsync(session);

            return CreatedAtAction(nameof(GetById), new { id = session.Id }, session);
        }
    }
}
