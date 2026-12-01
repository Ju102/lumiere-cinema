using LumiereCinema.API.Models;
using MongoDB.Driver;

namespace LumiereCinema.API.Services
{
    public class MongoDbService
    {
        private readonly IMongoDatabase _database;

        public MongoDbService(string connectionString, string databaseName)
        {
            var client = new MongoClient(connectionString);
            _database = client.GetDatabase(databaseName);
            var emailIndexKeys = Builders<User>.IndexKeys.Ascending(u => u.Email);
            var emailIndexOptions = new CreateIndexOptions { Unique = true };
            Users.Indexes.CreateOne(new CreateIndexModel<User>(emailIndexKeys, emailIndexOptions));
        }
            
        public IMongoCollection<Movie> Movies => _database.GetCollection<Movie>("movies");
        public IMongoCollection<Session> Sessions => _database.GetCollection<Session>("sessions");
        public IMongoCollection<Booking> Bookings => _database.GetCollection<Booking>("bookings");
        public IMongoCollection<User> Users => _database.GetCollection<User>("users");

        public async Task EnsureAdminSeededAsync(IConfiguration configuration)
        {
            var indexKeys = Builders<User>.IndexKeys.Ascending(u => u.Email);
            var indexOptions = new CreateIndexOptions { Unique = true };
            await Users.Indexes.CreateOneAsync(new CreateIndexModel<User>(indexKeys, indexOptions));

            var adminEmail = configuration["AdminSettings:Email"]?.Trim().ToLowerInvariant();
            var adminPassword = configuration["AdminSettings:Password"];

            if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
                return;

            var adminExists = await Users.Find(u => u.Email == adminEmail).AnyAsync();
            if (!adminExists)
            {
                var hasher = new Microsoft.AspNetCore.Identity.PasswordHasher<User>();
                var adminUser = new User
                {
                    Email = adminEmail,
                    Role = "Admin",
                    CreatedAt = DateTime.UtcNow
                };
                adminUser.PasswordHash = hasher.HashPassword(adminUser, adminPassword);

                await Users.InsertOneAsync(adminUser);
            }
        }
    }
}
