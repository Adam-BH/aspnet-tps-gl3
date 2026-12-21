var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

// Routage par attributs ([Route], [HttpGet]...) : MovieController
app.MapControllers();

// Routage conventionnel : la route la plus spécifique est déclarée avant "default".
// Même format que la route par attributs, avec le préfixe "films" pour éviter le doublon d'URL.
app.MapControllerRoute(
    name: "MovieByRelease",
    pattern: "films/released/{year:int:length(4)}/{month:int:range(1,12)?}",
    defaults: new { controller = "Release", action = "ByRelease" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
