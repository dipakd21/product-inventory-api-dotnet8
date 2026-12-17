using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Configurations;

/// <summary>
/// EF Core entity configuration for [dbo].[RefreshToken].
/// </summary>
public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshToken", "dbo");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Token)
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(t => t.CreatedByIp)
            .HasMaxLength(64);

        builder.Property(t => t.RevokedByIp)
            .HasMaxLength(64);

        builder.Property(t => t.ReplacedByToken)
            .HasMaxLength(256);

        builder.Property(t => t.CreatedOn)
            .HasColumnType("datetime")
            .IsRequired();

        builder.Property(t => t.ExpiresAt)
            .HasColumnType("datetime")
            .IsRequired();

        builder.Property(t => t.RevokedAt)
            .HasColumnType("datetime");

        builder.Ignore(t => t.IsExpired);
        builder.Ignore(t => t.IsRevoked);
        builder.Ignore(t => t.IsActive);

        builder.HasIndex(t => t.Token)
            .IsUnique()
            .HasDatabaseName("UX_RefreshToken_Token");

        builder.HasIndex(t => t.UserId)
            .HasDatabaseName("IX_RefreshToken_UserId");
    }
}
