using Microsoft.AspNetCore.Mvc;
using AspCoreFirstApp.Models;

namespace AspCoreFirstApp.Controllers;

[Route("Movie")]
public class MovieController : Controller
{
    // Données statiques (pas encore de base de données dans le TP1)
    private static readonly List<Movie> Movies = new()
    {
        new Movie { Id = 1, Name = "Inception" },
        new Movie { Id = 2, Name = "The Matrix" },
        new Movie { Id = 3, Name = "Interstellar" },
        new Movie { Id = 4, Name = "Blade Runner 2049" }
    };

    private static readonly List<Customer> Customers = new()
    {
        new Customer { Id = 1, Name = "Amal" },
        new Customer { Id = 2, Name = "Youssef" },
        new Customer { Id = 3, Name = "Ines" }
    };

    // Réservations : Id du film -> Ids des clients
    private static readonly Dictionary<int, int[]> Reservations = new()
    {
        [1] = new[] { 1, 2 },
        [2] = new[] { 3 },
        [3] = new[] { 1, 2, 3 }
    };

    // GET /Movie et /Movie/Index
    [HttpGet("")]
    [HttpGet("Index")]
    public IActionResult Index()
    {
        return View(Movies);
    }

    // GET /Movie/Edit/1
    [HttpGet("Edit/{id:int}")]
    public IActionResult Edit(int id)
    {
        return Content("Test Id " + id);
    }

    // Q1 à Q4, routage par attributs : /Movie/released/2020/03 ou /Movie/released/2020
    // year : entier de 4 chiffres ; month : optionnel, entre 1 et 12
    [HttpGet("released/{year:int:length(4)}/{month:int:range(1,12)?}")]
    public IActionResult ByRelease(int year, int? month)
    {
        return Content(FormatRelease(year, month));
    }

    // La version conventionnelle est dans ReleaseController : un contrôleur annoté [Route]
    // n'est plus accessible par les routes conventionnelles de Program.cs.
    internal static string FormatRelease(int year, int? month)
        => month is null ? $"Films sortis en {year}" : $"Films sortis en {month:00}/{year}";

    // Q5 : un film et la liste des clients qui l'ont réservé
    [HttpGet("Details/{id:int}")]
    public IActionResult Details(int id)
    {
        var movie = Movies.FirstOrDefault(m => m.Id == id);
        if (movie is null) return NotFound();

        var ids = Reservations.GetValueOrDefault(id, Array.Empty<int>());
        var viewModel = new MovieCustomerViewModel
        {
            Movie = movie,
            Customers = Customers.Where(c => ids.Contains(c.Id)).ToList()
        };
        return View(viewModel);
    }

    // Q6 : GET /Movie/CustomerDetails/1
    [HttpGet("CustomerDetails/{id:int}")]
    public IActionResult CustomerDetails(int id)
    {
        var customer = Customers.FirstOrDefault(c => c.Id == id);
        return Content(customer?.Name ?? "Client introuvable");
    }
}
