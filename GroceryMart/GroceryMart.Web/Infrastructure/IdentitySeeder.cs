using GroceryMart.Web.Models.Identity;
using Microsoft.AspNetCore.Identity;

namespace GroceryMart.Web.Infrastructure;

// Runs once at startup. Makes sure the roles exist and creates the admin account
// from User Secrets, so the admin password never appears in code or git.
public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("IdentitySeeder");

        foreach (var role in new[] { AppRoles.Admin, AppRoles.Customer, AppRoles.DeliveryAgent })
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new IdentityRole(role));

        var email = config["Seed:AdminEmail"];
        var password = config["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Seed:AdminEmail / Seed:AdminPassword not set in User Secrets; admin user not created.");
            return;
        }

        var existing = await users.FindByEmailAsync(email);
        if (existing is not null)
        {
            if (!await users.IsInRoleAsync(existing, AppRoles.Admin))
            {
                // The admin email was registered as a normal customer before the seed ran.
                // Promoting it is only safe on a developer machine: in production anyone could have
                // registered that address (emails are not confirmed), so we only warn there.
                var env = scope.ServiceProvider.GetRequiredService<IHostEnvironment>();
                if (env.IsDevelopment())
                {
                    await users.AddToRoleAsync(existing, AppRoles.Admin);
                    logger.LogWarning("Existing user {Email} was promoted to Admin (Development only).", email);
                }
                else
                {
                    logger.LogWarning("User {Email} exists but is not an Admin. Promote it manually.", email);
                }
            }
            return;
        }

        var admin = new AppUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = "Administrator"
        };
        var result = await users.CreateAsync(admin, password);
        if (!result.Succeeded)
        {
            logger.LogError("Admin seed failed: {Errors}", string.Join("; ", result.Errors.Select(e => e.Description)));
            return;
        }
        await users.AddToRoleAsync(admin, AppRoles.Admin);
    }
}
