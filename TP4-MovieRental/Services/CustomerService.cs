using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Repositories;

namespace MovieRental.Services;

public class CustomerService : ICustomerService
{
    private const int StandardMembershipId = 1;

    private readonly IGenericRepository<Customer> _customers;
    private readonly IRentalUnitOfWork _unitOfWork;
    private readonly UserManager<ApplicationUser> _userManager;

    public CustomerService(IGenericRepository<Customer> customers, IRentalUnitOfWork unitOfWork,
        UserManager<ApplicationUser> userManager)
    {
        _customers = customers;
        _unitOfWork = unitOfWork;
        _userManager = userManager;
    }

    // Appelée à l'inscription, puis de nouveau avant chaque location (Q8).
    // Elle peut être rejouée sans créer de doublon : on recherche d'abord le client par UserId.
    public async Task<int> EnsureCustomerAsync(ApplicationUser user)
    {
        if (user.CustomerId is int existingId) return existingId;

        var customer = await _customers.Query().FirstOrDefaultAsync(c => c.UserId == user.Id);
        if (customer is null)
        {
            customer = new Customer
            {
                Name = user.Email!,
                Email = user.Email,
                UserId = user.Id,
                MembershipTypeId = StandardMembershipId
            };
            await _customers.AddAsync(customer);
            await _unitOfWork.SaveChangesAsync();
        }

        user.CustomerId = customer.Id;
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            throw new InvalidOperationException("Le client n'a pas pu être lié au compte.");
        return customer.Id;
    }
}
