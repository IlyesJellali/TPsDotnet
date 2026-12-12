using AspCoreCinemaTP4.Models;
using Microsoft.AspNetCore.Identity;

namespace AspCoreCinemaTP4.Data
{
    // crée les rôles et le compte admin au démarrage s'ils n'existent pas
    public static class IdentitySeeder
    {
        public static async Task SeedAsync(IServiceProvider services, IConfiguration config, ILogger logger)
        {
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

            foreach (var role in new[] { Roles.Admin, Roles.Customer })
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));
            }

            // l'e-mail est dans appsettings.json, le mot de passe dans les User Secrets (jamais dans le code)
            var email = config["AdminAccount:Email"];
            var password = config["AdminAccount:Password"];

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning("Compte admin non créé : AdminAccount:Password manque (dotnet user-secrets set \"AdminAccount:Password\" \"...\")");
                return;
            }

            if (await userManager.FindByEmailAsync(email) is not null) return;

            var admin = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true };
            var result = await userManager.CreateAsync(admin, password);

            if (result.Succeeded)
                await userManager.AddToRoleAsync(admin, Roles.Admin);
            else
                logger.LogError("Création de l'admin impossible : {Errors}",
                    string.Join(" ", result.Errors.Select(e => e.Description)));
        }
    }
}
