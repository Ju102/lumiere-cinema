using Azure.Core;
using Azure.Identity;
using LumiereCinema.API.Services;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Services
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

// Azure Key Vault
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

// App settings & Services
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

var app = builder.Build();

// HTTP request pipeline
app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseCors("FrontendPolicy");
app.UseAuthorization();

// Endpoints
app.MapOpenApi();
app.MapScalarApiReference();
app.MapGet("/", () => Results.Redirect("/scalar"))
   .ExcludeFromDescription();

app.MapControllers();

app.Run();