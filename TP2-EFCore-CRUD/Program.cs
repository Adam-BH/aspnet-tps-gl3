using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using Tp2MovieApp.Data;
using Tp2MovieApp.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// Catalogue (Movie, Genre)
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// Location (Customer, Rental) : deuxième base de données
builder.Services.AddDbContext<RentalDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection2")));

// MongoDB (avis) : MongoClient est thread-safe, une seule instance suffit
builder.Services.AddSingleton<IMongoDatabase>(_ =>
{
    var settings = MongoClientSettings.FromConnectionString(
        builder.Configuration["MongoDb:ConnectionString"]);
    settings.ServerSelectionTimeout = TimeSpan.FromSeconds(3);
    return new MongoClient(settings).GetDatabase(builder.Configuration["MongoDb:Database"]);
});
builder.Services.AddScoped<ReviewService>();

var app = builder.Build();

app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Movie}/{action=Index}/{id?}");

app.Run();
