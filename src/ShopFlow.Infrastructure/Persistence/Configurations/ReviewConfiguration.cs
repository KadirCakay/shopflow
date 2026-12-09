using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopFlow.Domain.Catalog;
using ShopFlow.Domain.Reviews;
using ShopFlow.Infrastructure.Identity;

namespace ShopFlow.Infrastructure.Persistence.Configurations;

internal sealed class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.AuthorName).HasMaxLength(Review.AuthorNameMaxLength).IsRequired();
        builder.Property(r => r.Title).HasMaxLength(Review.TitleMaxLength);
        builder.Property(r => r.Comment).HasMaxLength(Review.CommentMaxLength).IsRequired();

        // One review per customer and product. Also serves "reviews of a product" (product_id is the leading column).
        builder.HasIndex(r => new { r.ProductId, r.UserId }).IsUnique();

        builder.HasOne<Product>().WithMany().HasForeignKey(r => r.ProductId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);

        builder.ToTable(t => t.HasCheckConstraint("ck_reviews_rating_range", $"rating BETWEEN {Review.MinRating} AND {Review.MaxRating}"));
    }
}
