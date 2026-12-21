using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Tp3MovieApp.Data;
using Tp3MovieApp.Models;
using Tp3MovieApp.ViewModels;

namespace Tp3MovieApp.Controllers;

public class CustomerController : Controller
{
    private readonly RentalDbContext _db;

    public CustomerController(RentalDbContext db) => _db = db;

    // Solution 1 : Include (toutes les colonnes de Customer et MembershipType)
    public async Task<IActionResult> Index()
    {
        var customers = await _db.Customers
            .AsNoTracking()
            .Include(c => c.MembershipType)
            .OrderBy(c => c.Name)
            .ToListAsync();
        return View(customers);
    }

    // Solution 2 : Select vers un ViewModel (uniquement les colonnes utiles)
    public async Task<IActionResult> IndexSelect()
    {
        var customers = await SelectQuery().ToListAsync();
        return View(customers);
    }

    // GET /Customer/Sql : le SQL généré par les deux solutions
    public IActionResult Sql()
    {
        var include = _db.Customers.AsNoTracking().Include(c => c.MembershipType).OrderBy(c => c.Name);
        return Content($"--- Include ---\n{include.ToQueryString()}\n\n--- Select ---\n{SelectQuery().ToQueryString()}");
    }

    public IActionResult Create()
    {
        LoadMemberships();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Email,MembershipTypeId")] Customer c)
    {
        if (!ModelState.IsValid)
        {
            // Toutes les erreurs de liaison et de validation, dans une seule liste
            ViewBag.Errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();
            LoadMemberships();
            return View(c);
        }

        _db.Customers.Add(c);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private IQueryable<CustomerListItemViewModel> SelectQuery()
        => _db.Customers
            .OrderBy(c => c.Name)
            .Select(c => new CustomerListItemViewModel
            {
                Name = c.Name,
                Email = c.Email,
                MembershipName = c.MembershipType!.Name,
                DiscountPercent = c.MembershipType.DiscountPercent
            });

    private void LoadMemberships()
    {
        ViewBag.Memberships = _db.MembershipTypes
            .AsNoTracking()
            .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
            .ToList();
    }
}
