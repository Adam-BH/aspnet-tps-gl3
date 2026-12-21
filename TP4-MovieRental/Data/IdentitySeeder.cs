using Microsoft.AspNetCore.Identity;
using MovieRental.Models;

namespace MovieRental.Data;

// Crée au démarrage les rôles et le compte administrateur s'ils n'existent pas
public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in new[] { Roles.Admin, Roles.Customer })
        {
            if (!await roleManager.RoleExistsAsync(role))
                Check(await roleManager.CreateAsync(new IdentityRole(role)));
        }

        // Le mot de passe vient de User Secrets ou de la variable Admin__Password, jamais du code :
        // dotnet user-secrets set "Admin:Password" "..."
        var email = configuration["Admin:Email"];
        var password = configuration["Admin:Password"];
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            logger.LogWarning("Admin:Password n'est pas configuré : le compte administrateur n'est pas créé.");
            return;
        }

        var admin = await userManager.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser { UserName = email, Email = email, City = "Tunis" };
            Check(await userManager.CreateAsync(admin, password));
        }
        if (!await userManager.IsInRoleAsync(admin, Roles.Admin))
            Check(await userManager.AddToRoleAsync(admin, Roles.Admin));
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
