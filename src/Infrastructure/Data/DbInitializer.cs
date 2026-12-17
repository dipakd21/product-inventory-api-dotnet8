using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Data;

/// <summary>
/// Seeds default authentication accounts and sample product inventory records if none exist.
/// </summary>
public static class DbInitializer
{
    public static async Task SeedAsync(
        ApplicationDbContext context,
        IPasswordHasher passwordHasher,
        ILogger logger)
    {
        if (!await context.Users.AnyAsync())
        {
            var now = DateTime.UtcNow;

            var users = new[]
            {
                new AppUser
                {
                    Username = "admin",
                    Email = "admin@productapi.local",
                    PasswordHash = passwordHasher.HashPassword("Admin@123"),
                    Role = UserRole.Admin,
                    IsActive = true,
                    CreatedOn = now
                },
                new AppUser
                {
                    Username = "standarduser",
                    Email = "user@productapi.local",
                    PasswordHash = passwordHasher.HashPassword("User@123"),
                    Role = UserRole.User,
                    IsActive = true,
                    CreatedOn = now
                }
            };

            await context.Users.AddRangeAsync(users);
            await context.SaveChangesAsync();
            logger.LogInformation("Seeded default Admin and User accounts.");
        }

        if (!await context.Products.AnyAsync())
        {
            var now = DateTime.UtcNow;

            var products = new[]
            {
                new Product
                {
                    ProductName = "Wireless Mechanical Keyboard",
                    CreatedBy = "admin",
                    CreatedOn = now,
                    Items = new List<Item>
                    {
                        new() { Quantity = 50 },
                        new() { Quantity = 25 }
                    }
                },
                new Product
                {
                    ProductName = "Ergonomic 4K Monitor",
                    CreatedBy = "admin",
                    CreatedOn = now,
                    Items = new List<Item>
                    {
                        new() { Quantity = 15 }
                    }
                },
                new Product
                {
                    ProductName = "USB-C Multiport Hub",
                    CreatedBy = "admin",
                    CreatedOn = now,
                    Items = new List<Item>
                    {
                        new() { Quantity = 120 }
                    }
                }
            };

            await context.Products.AddRangeAsync(products);
            await context.SaveChangesAsync();
            logger.LogInformation("Seeded initial Product and Item sample records.");
        }
    }
}
