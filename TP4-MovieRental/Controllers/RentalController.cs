using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MovieRental.Models;
using MovieRental.Services;

namespace MovieRental.Controllers;

[Authorize]
public class RentalController : Controller
{
    private readonly IRentalService _rentals;
    private readonly ICustomerService _customers;
    private readonly UserManager<ApplicationUser> _userManager;

    public RentalController(IRentalService rentals, ICustomerService customers,
        UserManager<ApplicationUser> userManager)
    {
        _rentals = rentals;
        _customers = customers;
        _userManager = userManager;
    }

    [HttpPost("/Rental/Louer/{movieId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Louer(int movieId)
    {
        var user = await GetCurrentUserAsync();
        if (user is null) return Challenge();

        // Crée le client maintenant s'il n'a pas pu l'être à l'inscription (Q8)
        var customerId = await _customers.EnsureCustomerAsync(user);

        var result = await _rentals.RentAsync(movieId, customerId);
        if (!result.Success)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction("Index", "Movie");
        }

        TempData["Success"] = "Film loué avec succès.";
        return RedirectToAction(nameof(MesLocations));
    }

    public async Task<IActionResult> MesLocations()
    {
        var user = await GetCurrentUserAsync();
        if (user is null) return Challenge();

        // Compte sans client : aucune location pour le moment (les Id commencent à 1)
        return View(await _rentals.GetRentalHistoryAsync(user.CustomerId ?? 0));
    }

    // Q11 : 404 si la location n'existe pas ou appartient à un autre client
    public async Task<IActionResult> Details(int id)
    {
        var user = await GetCurrentUserAsync();
        if (user is null) return Challenge();

        var rental = await _rentals.GetRentalDetailsAsync(id, user.CustomerId ?? 0);
        return rental is null ? NotFound() : View(rental);
    }

    private async Task<ApplicationUser?> GetCurrentUserAsync()
    {
        var userId = _userManager.GetUserId(User);
        return userId is null ? null : await _userManager.FindByIdAsync(userId);
    }
}
