using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Configurations;

/// <summary>
/// EF Core entity configuration for [dbo].[Product].
/// </summary>
public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Product", "dbo");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id)
            .HasColumnName("Id")
            .ValueGeneratedOnAdd();

        builder.Property(p => p.ProductName)
            .HasColumnName("ProductName")
            .HasColumnType("nvarchar(255)")
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(p => p.CreatedBy)
            .HasColumnName("CreatedBy")
            .HasColumnType("nvarchar(100)")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(p => p.CreatedOn)
            .HasColumnName("CreatedOn")
            .HasColumnType("datetime")
            .IsRequired();

        builder.Property(p => p.ModifiedBy)
            .HasColumnName("ModifiedBy")
            .HasColumnType("nvarchar(100)")
            .HasMaxLength(100)
            .IsRequired(false);

        builder.Property(p => p.ModifiedOn)
            .HasColumnName("ModifiedOn")
            .HasColumnType("datetime")
            .IsRequired(false);

        builder.Ignore(p => p.DomainEvents);

        builder.HasIndex(p => p.ProductName)
            .HasDatabaseName("IX_Product_ProductName");

        builder.HasIndex(p => p.CreatedOn)
            .HasDatabaseName("IX_Product_CreatedOn");

        builder.HasMany(p => p.Items)
            .WithOne(i => i.Product)
            .HasForeignKey(i => i.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
