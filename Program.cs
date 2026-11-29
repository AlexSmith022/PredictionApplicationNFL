using Microsoft.EntityFrameworkCore;
using NFLPredictions.Data;
using NFLPredictions.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Configure PostgreSQL database.
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")));


// Register HTTP client services.
builder.Services.AddHttpClient<BallDontLieNflService>();

// Register data import services.
builder.Services.AddScoped<NflDataImportService>();
builder.Services.AddScoped<TeamStatisticsService>();
builder.Services.AddScoped<PredictionService>();


var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
app.MapControllers();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();