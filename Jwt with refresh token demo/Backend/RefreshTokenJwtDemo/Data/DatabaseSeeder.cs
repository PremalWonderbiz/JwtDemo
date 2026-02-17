using Microsoft.EntityFrameworkCore;
using RefreshTokenJwtDemo.Models;
using RefreshTokenJwtDemo.Services;

namespace RefreshTokenJwtDemo.Data
{
    public static class DatabaseSeeder
    {
        public static async Task SeedUsersAsync(ApplicationDbContext context, PasswordService passwordService)
        {
            if (await context.Users.AnyAsync())
                return;

            var users = new[]
            {
                new User
                {
                    Email = "admin@example.com",
                    PasswordHash = passwordService.HashPassword("Admin123!"),
                    FirstName = "Admin",
                    LastName = "User",
                    Roles = "Admin,User",
                    IsActive = true,
                    EmailConfirmed = true
                },
                new User
                {
                    Email = "user@example.com",
                    PasswordHash = passwordService.HashPassword("User123!"),
                    FirstName = "Test",
                    LastName = "User",
                    Roles = "User",
                    IsActive = true,
                    EmailConfirmed = true
                }
            };

            context.Users.AddRange(users);
            await context.SaveChangesAsync();
        }

        public static async Task InitializeDatabaseAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var passwordService = scope.ServiceProvider.GetRequiredService<PasswordService>();

            await context.Database.MigrateAsync();
            await SeedUsersAsync(context, passwordService);
        }
    }
}
