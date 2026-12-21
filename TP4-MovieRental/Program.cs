using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using MovieRental.Data;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.Services;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

// Un contexte et une base par responsabilité
builder.Services.AddDbContext<CatalogDbContext>(options =>
    options.UseSqlServer(configuration.GetConnectionString("CatalogConnection")));
builder.Services.AddDbContext<RentalDbContext>(options =>
    options.UseSqlServer(configuration.GetConnectionString("RentalConnection")));
builder.Services.AddDbContext<AppIdentityDbContext>(options =>
    options.UseSqlServer(configuration.GetConnectionString("IdentityConnection")));

// MongoDB (avis)
builder.Services.AddSingleton<IMongoDatabase>(_ =>
{
    var settings = MongoClientSettings.FromConnectionString(configuration["MongoDb:ConnectionString"]);
    settings.ServerSelectionTimeout = TimeSpan.FromSeconds(3);
    return new MongoClient(settings).GetDatabase(configuration["MongoDb:Database"]);
});

// Repositories : chaque entité est associée au contexte qui la contient (Q1)
builder.Services.AddScoped<IGenericRepository<Genre>, CatalogRepository<Genre>>();
builder.Services.AddScoped<IGenericRepository<Rental>, RentalRepository<Rental>>();
builder.Services.AddScoped<IGenericRepository<Customer>, RentalRepository<Customer>>();
builder.Services.AddScoped<IMovieRepository, MovieRepository>();
builder.Services.AddScoped<IReviewRepository, ReviewRepository>();
builder.Services.AddScoped<ICatalogUnitOfWork, CatalogUnitOfWork>();
builder.Services.AddScoped<IRentalUnitOfWork, RentalUnitOfWork>();

// Services métier : scoped, comme les DbContext dont ils dépendent (Q5)
builder.Services.AddScoped<IMovieService, MovieService>();
builder.Services.AddScoped<IGenreService, GenreService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IRentalService, RentalService>();

// Identity
builder.Services
    .AddDefaultIdentity<ApplicationUser>(options => options.SignIn.RequireConfirmedAccount = false)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AppIdentityDbContext>();

builder.Services.Configure<IdentityOptions>(options =>
{
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.User.RequireUniqueEmail = true;
});

var app = builder.Build();

// Migrations et données initiales (rôles, administrateur)
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    await services.GetRequiredService<CatalogDbContext>().Database.MigrateAsync();
    await services.GetRequiredService<RentalDbContext>().Database.MigrateAsync();
    await services.GetRequiredService<AppIdentityDbContext>().Database.MigrateAsync();
    await IdentitySeeder.SeedAsync(services, app.Configuration, app.Logger);
}

app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();   // 1. Qui est l'utilisateur ?
app.UseAuthorization();    // 2. A-t-il le droit ?

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Movie}/{action=Index}/{id?}");
app.MapRazorPages();

app.Run();
