using System.Security.Cryptography;
using System.Text;
using DaggerHeart.Api.Data;
using DaggerHeart.Api.Features.Maps;
using DaggerHeart.Api.Features.Users;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

if (!builder.Environment.IsDevelopment())
{
    throw new InvalidOperationException(
        "This starter has no authentication. Run locally in Development only until authentication and campaign authorization are implemented.");
}

builder.Services.AddProblemDetails();
builder.Services.AddControllers();

// Without a configured key, a random one is used and tokens stop working on restart.
var configuredKey = builder.Configuration["Jwt:SigningKey"];
var keyBytes = string.IsNullOrWhiteSpace(configuredKey)
    ? RandomNumberGenerator.GetBytes(64)
    : Encoding.UTF8.GetBytes(configuredKey);
if (keyBytes.Length < 32)
{
    throw new InvalidOperationException("Jwt:SigningKey must be at least 32 characters.");
}

var signingKey = new SymmetricSecurityKey(keyBytes);
builder.Services.AddSingleton(signingKey);
builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<UploadStorage>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = TokenService.Issuer,
            ValidAudience = TokenService.Audience,
            IssuerSigningKey = signingKey,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddDbContext<CampaignDbContext>((services, options) =>
{
    var configuration = services.GetRequiredService<IConfiguration>();
    var connectionString = configuration.GetConnectionString("Campaigns");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        var environment = services.GetRequiredService<IHostEnvironment>();
        var dataDirectory = Path.Combine(environment.ContentRootPath, "App_Data");
        Directory.CreateDirectory(dataDirectory);
        connectionString = $"Data Source={Path.Combine(dataDirectory, "campaigns.db")}";
    }

    options.UseSqlite(connectionString);
});

var app = builder.Build();

app.UseExceptionHandler();

await using (var scope = app.Services.CreateAsyncScope())
{
    var database = scope.ServiceProvider.GetRequiredService<CampaignDbContext>();
    await database.Database.MigrateAsync();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program;
