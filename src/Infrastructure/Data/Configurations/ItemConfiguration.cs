using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Configurations;

/// <summary>
/// EF Core entity configuration for [dbo].[Item].
/// </summary>
public class ItemConfiguration : IEntityTypeConfiguration<Item>
{
    public void Configure(EntityTypeBuilder<Item> builder)
    {
        builder.ToTable("Item", "dbo");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.Id)
            .HasColumnName("Id")
            .ValueGeneratedOnAdd();

        builder.Property(i => i.ProductId)
            .HasColumnName("ProductId")
            .IsRequired();

        builder.Property(i => i.Quantity)
            .HasColumnName("Quantity")
            .IsRequired();

        builder.HasIndex(i => i.ProductId)
            .HasDatabaseName("IX_Item_ProductId");
    }
}
