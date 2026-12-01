using System.Text;
using Azure.Core;
using Azure.Identity;
using LumiereCinema.API.Models;
using LumiereCinema.API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using MongoDB.Driver;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// 1. Azure Key Vault
string? keyVaultUrl = builder.Configuration["KeyVault:Url"];
if (!string.IsNullOrWhiteSpace(keyVaultUrl))
{
    TokenCredential credential = builder.Environment.IsDevelopment()
        ? new ChainedTokenCredential(
            new VisualStudioCredential(),
            new AzureCliCredential())
        : new ManagedIdentityCredential();

    builder.Configuration.AddAzureKeyVault(new Uri(keyVaultUrl), credential);
}

// 2. Core & CORS
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

string[] allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? ["http://localhost:4200"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// 3. Autenticación y Autorización (JWT)
string jwtSecretKey = builder.Configuration["JwtSettings:SecretKey"]
    ?? throw new InvalidOperationException("La clave secreta de JWT no está configurada.");
string jwtIssuer = builder.Configuration["JwtSettings:Issuer"]
    ?? throw new InvalidOperationException("Falta JwtSettings:Issuer.");
string jwtAudience = builder.Configuration["JwtSettings:Audience"]
    ?? throw new InvalidOperationException("Falta JwtSettings:Audience.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecretKey)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddAuthorization();

// 4. Servicios de infraestructura y seguridad
string connectionString = builder.Configuration["MongoDbSettings:ConnectionString"]
    ?? throw new InvalidOperationException("Falta la cadena de conexión a MongoDB.");
string databaseName = builder.Configuration["MongoDbSettings:DatabaseName"]
    ?? throw new InvalidOperationException("Falta el nombre de la BD de MongoDB.");

string storageConnectionString = builder.Configuration["AzureStorage:ConnectionString"]
    ?? throw new InvalidOperationException("Falta la cadena de conexión de Azure Storage.");
string containerName = builder.Configuration["AzureStorage:ContainerName"]
    ?? throw new InvalidOperationException("Falta el nombre del contenedor de Azure Storage.");

builder.Services.AddSingleton(new MongoDbService(connectionString, databaseName));
builder.Services.AddSingleton(new BlobStorageService(storageConnectionString, containerName));
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();

var app = builder.Build();

// Crear el usuario Admin inicial si no existe
await SeedAdminUserAsync(app);

// 5. HTTP request pipeline
app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseCors("FrontendPolicy");
app.UseAuthentication();
app.UseAuthorization();

// 6. Endpoints
app.MapOpenApi();
app.MapScalarApiReference();
app.MapGet("/", () => Results.Redirect("/scalar"))
   .ExcludeFromDescription();

app.MapControllers();

app.Run();

static async Task SeedAdminUserAsync(WebApplication app)
{
    var adminEmail = app.Configuration["AdminSettings:Email"]?.Trim().ToLowerInvariant();
    var adminPassword = app.Configuration["AdminSettings:Password"];

    if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
        return;

    var mongoDb = app.Services.GetRequiredService<MongoDbService>();
    var hasher = app.Services.GetRequiredService<IPasswordHasher<User>>();

    var exists = await mongoDb.Users.Find(u => u.Email == adminEmail).AnyAsync();
    if (exists)
        return;

    var admin = new User
    {
        Name = "Administrador",
        Email = adminEmail,
        Role = "admin",
        CreatedAt = DateTime.UtcNow
    };
    admin.PasswordHash = hasher.HashPassword(admin, adminPassword);

    await mongoDb.Users.InsertOneAsync(admin);
}