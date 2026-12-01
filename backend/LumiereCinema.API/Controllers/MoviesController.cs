using LumiereCinema.API.Models;
using LumiereCinema.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using System.Text.RegularExpressions;

namespace LumiereCinema.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MoviesController : ControllerBase
    {
        private readonly MongoDbService _mongoDb;
        private readonly BlobStorageService _blobStorage;

        public MoviesController(MongoDbService mongoDb, BlobStorageService blobStorage)
        {
            _mongoDb = mongoDb;
            _blobStorage = blobStorage;
        }

        [HttpGet]
        public async Task<ActionResult<List<Movie>>> GetAll([FromQuery] string? search)
        {
            var filter = string.IsNullOrWhiteSpace(search)
                ? Builders<Movie>.Filter.Empty
                : Builders<Movie>.Filter.Regex(
                    m => m.Title,
                    new BsonRegularExpression(Regex.Escape(search.Trim()), "i"));

            var movies = await _mongoDb.Movies.Find(filter).ToListAsync();
            return Ok(movies);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Movie>> GetById(string id)
        {
            if (!ObjectId.TryParse(id, out _))
            {
                return BadRequest("Invalid ID format");
            }

            var movie = await _mongoDb.Movies
                .Find(m => m.Id == id)
                .FirstOrDefaultAsync();

            return movie == null ? NotFound() : Ok(movie);
        }

        [Authorize(Roles = "admin")]
        [HttpPost]
        public async Task<ActionResult<Movie>> Create(Movie movie)
        {
            if (string.IsNullOrWhiteSpace(movie.Title))
            {
                return BadRequest("Title is required.");
            }

            movie.Id = null;

            await _mongoDb.Movies.InsertOneAsync(movie);

            return CreatedAtAction(nameof(GetById), new { id = movie.Id }, movie);
        }

        [Authorize(Roles = "admin")]
        [HttpPost("{id}/poster")]
        public async Task<ActionResult<object>> UploadPoster(string id, IFormFile file)
        {
            if (!ObjectId.TryParse(id, out _))
                return BadRequest("Invalid ID format.");

            if (file is null || file.Length == 0)
                return BadRequest("Image upload required.");

            var allowedTypes = new[] { "image/jpeg", "image/png", "image/webp" };
            if (!allowedTypes.Contains(file.ContentType))
                return BadRequest("Only JPG, PNG o WebP images allowed.");

            var movieExists = await _mongoDb.Movies
                .Find(m => m.Id == id)
                .AnyAsync();

            if (!movieExists)
                return NotFound("The given movie does not exist.");

            var posterUrl = await _blobStorage.UploadPosterAsync(file);

            var update = Builders<Movie>.Update.Set(m => m.PosterUrl, posterUrl);
            await _mongoDb.Movies.UpdateOneAsync(m => m.Id == id, update);

            return Ok(new { posterUrl });
        }
    }
}
