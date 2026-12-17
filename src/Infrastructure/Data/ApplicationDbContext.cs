using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Data;

/// <summary>
/// Entity Framework Core database context for Product, Item, and Authentication entities.
/// </summary>
public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Item> Items => Set<Item>();
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // When targeting MySQL or InMemory providers, clear SQL Server-specific "dbo" schema
        // and T-SQL column types so EF Core Code-First maps cleanly to the active provider.
        if (!Database.IsSqlServer())
        {
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                entityType.SetSchema(null);

                foreach (var property in entityType.GetProperties())
                {
                    if (property.GetColumnType() is "nvarchar(255)" or "nvarchar(100)" or "datetime")
                    {
                        property.SetColumnType(null);
                    }
                }
            }
        }
    }
}
