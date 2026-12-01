using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using LumiereCinema.API.Models;
using LumiereCinema.API.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using MongoDB.Driver;

namespace LumiereCinema.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController(MongoDbService mongoDb, IPasswordHasher<User> passwordHasher, IConfiguration configuration) : ControllerBase
    {
        public record RegisterRequest(string Name, string Email, string Password);
        public record LoginRequest(string Email, string Password);
        public record AuthResponse(string Token, DateTime ExpiresAt, string Name, string Email, string Role);

        [HttpPost("register")]
        public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
                return BadRequest("El nombre es obligatorio.");

            var normalizedEmail = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(normalizedEmail) || !normalizedEmail.Contains('@'))
                return BadRequest("Introduce un email válido.");

            if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
                return BadRequest("La contraseña debe tener al menos 8 caracteres.");

            var user = new User
            {
                Name = request.Name.Trim(),
                Email = normalizedEmail,
                Role = "user",
                CreatedAt = DateTime.UtcNow
            };
            user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

            try
            {
                await mongoDb.Users.InsertOneAsync(user);
            }
            catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
            {
                return Conflict("Ya existe una cuenta registrada con ese email.");
            }

            return Created(string.Empty, GenerateAuthResponse(user));
        }

        [HttpPost("login")]
        public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
        {
            var normalizedEmail = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
            var user = await mongoDb.Users
                .Find(u => u.Email == normalizedEmail)
                .FirstOrDefaultAsync();

            if (user is null)
                return Unauthorized("Email o contraseña incorrectos.");

            var verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password ?? string.Empty);
            if (verification == PasswordVerificationResult.Failed)
                return Unauthorized("Email o contraseña incorrectos.");

            return Ok(GenerateAuthResponse(user));
        }

        private AuthResponse GenerateAuthResponse(User user)
        {
            var secretKey = configuration["JwtSettings:SecretKey"]
                ?? throw new InvalidOperationException("La clave secreta no ha podido ser encontrada.");
            var issuer = configuration["JwtSettings:Issuer"];
            var audience = configuration["JwtSettings:Audience"];
            var expirationMinutes = configuration.GetValue<int>("JwtSettings:ExpirationMinutes", 120);

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var expiresAt = DateTime.UtcNow.AddMinutes(expirationMinutes);

            var claims = new[]
            {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id!),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.Name, user.Name),
            new Claim(ClaimTypes.Role, user.Role)
        };

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: expiresAt,
                signingCredentials: credentials);

            var tokenString = new JwtSecurityTokenHandler().WriteToken(token);
            return new AuthResponse(tokenString, expiresAt, user.Name, user.Email, user.Role);
        }
    }
}
