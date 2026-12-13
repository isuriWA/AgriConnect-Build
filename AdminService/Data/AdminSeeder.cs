using AdminService.Entities;
using AdminService.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AdminService.Data;

///Creates the first administrator 
public static class AdminSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("AdminSeeder");

        try
        {
            var db = scope.ServiceProvider.GetRequiredService<AdminDbContext>();
        var seed = scope.ServiceProvider.GetRequiredService<IOptions<SeedAdminOptions>>().Value;

            if (await db.Admins.AnyAsync())
                return;

        var email = seed.Email;
        var password = seed.Password;
        var fullName = seed.FullName;

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password) || password.Length < 8)
            {
                logger.LogWarning("No admin exists and Seed:Admin is not configured (Email and a Password of 8+ characters). Set them with user-secrets and restart.");
                return;
            }

            db.Admins.Add(new AdminUser
            {
                FullName = string.IsNullOrWhiteSpace(fullName) ? "System Administrator" : fullName.Trim(),
                Email = email.Trim().ToLowerInvariant(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password)
            });
            await db.SaveChangesAsync();
            logger.LogInformation("Seeded the first administrator: {Email}", email);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not seed the first administrator. Have the migrations been applied?");
        }
    }
}
