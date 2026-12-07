using DaggerHeart.Api.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

if (!builder.Environment.IsDevelopment())
{
    throw new InvalidOperationException(
        "This starter has no authentication. Run locally in Development only until authentication and campaign authorization are implemented.");
}

builder.Services.AddProblemDetails();
builder.Services.AddControllers();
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

app.MapControllers();

app.Run();

public partial class Program;
