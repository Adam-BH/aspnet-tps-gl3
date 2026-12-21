using Microsoft.AspNetCore.Mvc;

namespace AspCoreFirstApp.Controllers;

// Q1 à Q3 : version « routage conventionnel » de ByRelease.
// Aucun attribut [Route] ici : l'URL est définie dans Program.cs (route "MovieByRelease").
public class ReleaseController : Controller
{
    public IActionResult ByRelease(int year, int? month)
    {
        return Content(MovieController.FormatRelease(year, month) + " (route conventionnelle)");
    }
}
