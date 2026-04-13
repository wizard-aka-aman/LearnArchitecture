
// ============================================================
// Data/DbSeeder.cs — Seeds initial data (admin user, roles)
// ============================================================

namespace AspNetDemo.Data;

using Microsoft.EntityFrameworkCore;
using AspNetDemo.Models.Entities;
using BCrypt.Net;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();

        // Seed roles
        if (!await db.Roles.AnyAsync())
        {
            db.Roles.AddRange(
                new Role { Name = "Admin" },
                new Role { Name = "Manager" },
                new Role { Name = "User" }
            );
            await db.SaveChangesAsync();
        }

        // Seed default admin user
        if (!await db.Users.AnyAsync(u => u.Email == "admin@demo.com"))
        {
            var adminUser = new User
            {
                Name = "Admin",
                Email = "admin@demo.com",
                PasswordHash = BCrypt.HashPassword("Admin@123"),
                IsActive = true
            };
            db.Users.Add(adminUser);
            await db.SaveChangesAsync();

            // Assign Admin role
            var adminRole = await db.Roles.FirstAsync(r => r.Name == "Admin");
            db.UserRoles.Add(new UserRole { UserId = adminUser.Id, RoleId = adminRole.Id });
            await db.SaveChangesAsync();
        }
    }
}