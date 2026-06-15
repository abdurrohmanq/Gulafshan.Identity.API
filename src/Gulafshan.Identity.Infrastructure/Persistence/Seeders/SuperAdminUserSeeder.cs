using Gulafshan.Identity.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Gulafshan.Identity.Infrastructure.Persistence.Seeders;

public static class SuperAdminUserSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<ApplicationDbContext>>();

        var email = configuration["SuperAdmin:Email"];
        var password = configuration["SuperAdmin:Password"];
        var fullName = configuration["SuperAdmin:FullName"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("SuperAdmin:Email yoki SuperAdmin:Password konfiguratsiyada topilmadi. Super admin user yaratilmadi.");
            return;
        }

        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            if (!await userManager.IsInRoleAsync(existing, "SuperAdmin"))
            {
                await userManager.AddToRoleAsync(existing, "SuperAdmin");
                logger.LogInformation("Mavjud user '{Email}' ga SuperAdmin roli berildi.", email);
            }
            return;
        }

        var admin = ApplicationUser.Create(email, fullName ?? "Administrator");
        admin.EmailConfirmed = true;

        var result = await userManager.CreateAsync(admin, password);
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            logger.LogError("Super admin user yaratishda xato: {Errors}", errors);
            return;
        }

        await userManager.AddToRoleAsync(admin, "SuperAdmin");
        logger.LogInformation("Super admin user '{Email}' muvaffaqiyatli yaratildi.", email);
    }
}
