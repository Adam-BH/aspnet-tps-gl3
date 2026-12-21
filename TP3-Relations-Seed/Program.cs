using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using Tp3MovieApp.Data;
using Tp3MovieApp.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(options =>
{
    // Messages de liaison en français (champ vide, texte dans un champ numérique...)
    options.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(_ => "Ce champ est obligatoire.");
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor(
        (value, field) => $"La valeur « {value} » n'est pas valide pour {field}.");
});

// Catalogue (Movie, Genre)
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// Location (Customer, Rental) : deuxième base de données
builder.Services.AddDbContext<RentalDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection2"))
    // Affiche dans la console le SQL généré (comparaison Include / Select)
    .LogTo(Console.WriteLine, LogLevel.Information));

// MongoDB (avis) : MongoClient est thread-safe, une seule instance suffit
builder.Services.AddSingleton<IMongoDatabase>(_ =>
{
    var settings = MongoClientSettings.FromConnectionString(
        builder.Configuration["MongoDb:ConnectionString"]);
    settings.ServerSelectionTimeout = TimeSpan.FromSeconds(3);
    return new MongoClient(settings).GetDatabase(builder.Configuration["MongoDb:Database"]);
});
builder.Services.AddScoped<ReviewService>();
builder.Services.AddScoped<RentalService>();

var app = builder.Build();

app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Movie}/{action=Index}/{id?}");

app.Run();
