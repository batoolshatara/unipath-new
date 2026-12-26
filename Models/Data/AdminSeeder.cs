
using Microsoft.AspNetCore.Identity;
using UniPath.Models;

namespace UniPath.Data
{
    public static class AdminSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();

            var roleManager = scope.ServiceProvider
                .GetRequiredService<RoleManager<IdentityRole>>();

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            // Create Admin Role
            if (!await roleManager.RoleExistsAsync("Admin"))
            {
                await roleManager.CreateAsync(
                    new IdentityRole("Admin"));
            }

            // Find Admin Account
            var adminEmail = "malakshatreet@gmail.com";

            var admin = await userManager.FindByEmailAsync(adminEmail);
if (admin == null)
            {
                admin = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true,
                    FullName = "Admin User" // احذفي هذا السطر إذا ApplicationUser ما فيه FullName
                };

                var result = await userManager.CreateAsync(admin, "Admin@12345");
                if (!result.Succeeded)
                {
                    throw new Exception(
                        $"Failed to create admin account: {string.Join(", ", result.Errors.Select(e => e.Description))}"
                    );
                }
            }

            // Assign Admin Role
            if (!await userManager.IsInRoleAsync(admin, "Admin"))
            {
                await userManager.AddToRoleAsync(admin, "Admin");
            }
        }
    }
}
