using Gulafshan.Identity.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Gulafshan.Identity.Infrastructure.Persistence.Seeders;

public static class AdminUserSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<ApplicationDbContext>>();

        var email = configuration["AdminUser:Email"];
        var password = configuration["AdminUser:Password"];
        var fullName = configuration["AdminUser:FullName"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("AdminUser:Email yoki AdminUser:Password konfiguratsiyada topilmadi. Admin user yaratilmadi.");
            return;
        }

        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            if (!await userManager.IsInRoleAsync(existing, "Admin"))
            {
                await userManager.AddToRoleAsync(existing, "Admin");
                logger.LogInformation("Mavjud user '{Email}' ga Admin roli berildi.", email);
            }
            return;
        }

        var admin = ApplicationUser.Create(email, fullName ?? "Administrator");
        admin.EmailConfirmed = true;

        var result = await userManager.CreateAsync(admin, password);
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            logger.LogError("Admin user yaratishda xato: {Errors}", errors);
            return;
        }

        await userManager.AddToRoleAsync(admin, "Admin");
        logger.LogInformation("Admin user '{Email}' muvaffaqiyatli yaratildi.", email);
    }
}
