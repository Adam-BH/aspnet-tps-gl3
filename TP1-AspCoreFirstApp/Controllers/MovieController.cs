using Microsoft.AspNetCore.Mvc;
using AspCoreFirstApp.Models;

namespace AspCoreFirstApp.Controllers;

public class MovieController : Controller
{
    // GET /Movie  or  /Movie/Index
    public IActionResult Index()
    {
        Movie movie = new Movie { Id = 1, Name = "Movie 1" };

        List<Movie> movies = new List<Movie>()
        {
            new Movie { Id = 2, Name = "Movie 2" },
            new Movie { Id = 3, Name = "Movie 3" },
            new Movie { Id = 4, Name = "Movie 4" },
        };
        return View(movies);
    }

    // GET /Movie/Edit/1   (the {id?} segment of the default route)
    public IActionResult Edit(int id)
    {
        return Content("Test Id " + id);
    }

    // ===================== "C'est à vous" — TODO =====================
    // 1-3. ByRelease(int year, int month) → /Movie/released/2020/03
    //      (route in Program.cs AND with [Route], constraints int:length(4), int:range(1,12))
    // 4.   Rewrite Index / Edit / ByRelease with attribute routing
    // 5.   Details(int id) → MovieCustomerViewModel (Models/ + Views/Movie/Details.cshtml)
    // 6.   CustomerDetails(int id) → Content(name) or "Client introuvable"
    // 7.   Styled Razor list + details views
}
