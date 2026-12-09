using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopFlow.Domain.Catalog;
using ShopFlow.Domain.Common;

namespace ShopFlow.Infrastructure.Persistence.Configurations;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Name).HasMaxLength(Product.NameMaxLength).IsRequired();
        builder.Property(p => p.Slug).HasMaxLength(Slug.MaxLength).IsRequired();
        builder.Property(p => p.Description).HasMaxLength(Product.DescriptionMaxLength).IsRequired();
        builder.Property(p => p.ImageUrl).HasMaxLength(Product.ImageUrlMaxLength);
        builder.Property(p => p.Price).HasPrecision(18, 2);

        // Npgsql maps a uint row version to PostgreSQL's xmin system column (no real column is created).
        builder.Property(p => p.Version).IsRowVersion();

        builder.HasIndex(p => p.Slug).IsUnique();

        // Default storefront sort is "newest": WHERE is_active ORDER BY created_at DESC.
        builder.HasIndex(p => new { p.IsActive, p.CreatedAt });

        builder.HasOne(p => p.Category)
            .WithMany()
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(t => t.HasCheckConstraint("ck_products_stock_non_negative", "stock_quantity >= 0"));
        builder.ToTable(t => t.HasCheckConstraint("ck_products_price_non_negative", "price >= 0"));
    }
}
