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
        }
            
        public IMongoCollection<Movie> Movies => _database.GetCollection<Movie>("movies");
        public IMongoCollection<Session> Sessions => _database.GetCollection<Session>("sessions");
        public IMongoCollection<Booking> Bookings => _database.GetCollection<Booking>("bookings");
    }
}
