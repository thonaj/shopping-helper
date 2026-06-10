using Microsoft.EntityFrameworkCore;
using ShoppingHelper.Api.Data;
using ShoppingHelper.Api.Services;
using ShoppingHelper.Api.Services.Scraping;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")
        ?? "Data Source=shoppinghelper.db"));

// Services
builder.Services.AddScoped<IPriceOptimizationService, PriceOptimizationService>();
builder.Services.AddSingleton<IScraperService, ScraperService>();

// HTTP client for scraping
builder.Services.AddHttpClient("ScraperClient", client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
})
.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
{
    AutomaticDecompression = System.Net.DecompressionMethods.GZip
                             | System.Net.DecompressionMethods.Deflate
                             | System.Net.DecompressionMethods.Brotli,
    AllowAutoRedirect = true,
    MaxAutomaticRedirections = 5
});

// CORS — allow Vue frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:5173", "http://localhost:3000")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("AllowFrontend");
app.MapControllers();

// Seed the database
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    context.Database.EnsureCreated();
    await DbInitializer.SeedAsync(context);
}

app.Run();
