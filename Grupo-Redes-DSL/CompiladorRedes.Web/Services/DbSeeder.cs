using CompiladorRedes.Web.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CompiladorRedes.Web.Services;

public static class DbSeeder
{
    public const string Admin = "Administrador";
    public const string Operator = "Operador";

    public static async Task SeedAsync(IServiceProvider sp, IConfiguration config)
    {
        await sp.GetRequiredService<AppDbContext>().Database.MigrateAsync();

        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { Admin, Operator })
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new IdentityRole(role));

        // El administrador inicial sale de User Secrets: nunca va en el repositorio.
        var email = config["Seed:AdminEmail"];
        var password = config["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;

        var users = sp.GetRequiredService<UserManager<IdentityUser>>();
        var admin = await users.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
            var created = await users.CreateAsync(admin, password);
            if (!created.Succeeded) return;
        }
        if (!await users.IsInRoleAsync(admin, Admin))
            await users.AddToRoleAsync(admin, Admin);
    }
}
