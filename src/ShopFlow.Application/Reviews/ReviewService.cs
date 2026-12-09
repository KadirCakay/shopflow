using FluentValidation;
using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Catalog;
using ShopFlow.Application.Common.Exceptions;
using ShopFlow.Application.Common.Extensions;
using ShopFlow.Application.Common.Interfaces;
using ShopFlow.Domain.Orders;
using ShopFlow.Domain.Reviews;

namespace ShopFlow.Application.Reviews;

/// <summary>
/// Product reviews. Anyone can read them; only a customer who bought the product (a paid, shipped or
/// delivered order containing it) can write one, and only once per product. Ratings are part of the cached
/// catalog data, so a new review invalidates the catalog cache.
/// </summary>
public sealed class ReviewService(
    IAppDbContext db,
    ICurrentUser currentUser,
    CatalogCache cache,
    TimeProvider timeProvider,
    IValidator<CreateReviewRequest> createValidator,
    IValidator<ReviewQuery> queryValidator)
{
    public async Task<ProductReviewsDto> GetForProductAsync(string slug, ReviewQuery query, CancellationToken cancellationToken)
    {
        await queryValidator.ValidateAndThrowAsync(query, cancellationToken);
        var productId = await FindActiveProductIdAsync(slug, cancellationToken);

        var reviews = db.Reviews.AsNoTracking().Where(r => r.ProductId == productId);

        var counts = await reviews
            .GroupBy(r => r.Rating)
            .Select(g => new { Rating = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);
        var distribution = Enumerable.Range(Review.MinRating, Review.MaxRating)
            .Select(rating => counts.FirstOrDefault(c => c.Rating == rating)?.Count ?? 0)
            .ToList();
        var total = distribution.Sum();
        var average = total == 0 ? 0 : counts.Sum(c => c.Rating * c.Count) / (double)total;

        var sorted = query.Sort switch
        {
            ReviewSort.Highest => reviews.OrderByDescending(r => r.Rating).ThenByDescending(r => r.CreatedAt),
            ReviewSort.Lowest => reviews.OrderBy(r => r.Rating).ThenByDescending(r => r.CreatedAt),
            _ => reviews.OrderByDescending(r => r.CreatedAt),
        };
        var page = await sorted
            .ThenBy(r => r.Id)
            .Select(r => new ReviewDto(r.Id, r.AuthorName, r.Rating, r.Title, r.Comment, r.CreatedAt))
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);

        return new ProductReviewsDto(new ReviewSummaryDto(Math.Round(average, 2), total, distribution), page);
    }

    public async Task<ReviewEligibilityDto> GetEligibilityAsync(string slug, CancellationToken cancellationToken)
    {
        var productId = await FindActiveProductIdAsync(slug, cancellationToken);
        var reason = await IneligibilityReasonAsync(productId, currentUser.RequiredUserId, cancellationToken);
        return new ReviewEligibilityDto(reason is null, reason);
    }

    public async Task<ReviewDto> CreateAsync(string slug, CreateReviewRequest request, CancellationToken cancellationToken)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);
        var productId = await FindActiveProductIdAsync(slug, cancellationToken);
        var userId = currentUser.RequiredUserId;

        switch (await IneligibilityReasonAsync(productId, userId, cancellationToken))
        {
            case ReviewEligibilityReasons.NotPurchased:
                throw new ConflictException("Only customers who bought this product can review it.");
            case ReviewEligibilityReasons.AlreadyReviewed:
                throw new ConflictException("You have already reviewed this product.");
        }

        var review = new Review(
            productId,
            userId,
            Review.ToAuthorName(currentUser.FullName ?? string.Empty),
            request.Rating,
            request.Title,
            request.Comment,
            timeProvider.GetUtcNow().UtcDateTime);
        db.Reviews.Add(review);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (!cancellationToken.IsCancellationRequested)
        {
            // Two parallel requests passed the check above; the unique (product, user) index stopped the second.
            db.ChangeTracker.Clear();
            if (await db.Reviews.AnyAsync(r => r.ProductId == productId && r.UserId == userId, cancellationToken))
            {
                throw new ConflictException("You have already reviewed this product.", ex);
            }

            throw;
        }

        await cache.InvalidateAsync(cancellationToken);
        return new ReviewDto(review.Id, review.AuthorName, review.Rating, review.Title, review.Comment, review.CreatedAt);
    }

    private async Task<string?> IneligibilityReasonAsync(Guid productId, Guid userId, CancellationToken cancellationToken)
    {
        if (await db.Reviews.AnyAsync(r => r.ProductId == productId && r.UserId == userId, cancellationToken))
        {
            return ReviewEligibilityReasons.AlreadyReviewed;
        }

        var bought = await db.Orders.AnyAsync(
            o => o.UserId == userId
                && OrderStatuses.Sold.Contains(o.Status)
                && o.Items.Any(i => i.ProductId == productId),
            cancellationToken);
        return bought ? null : ReviewEligibilityReasons.NotPurchased;
    }

    private async Task<Guid> FindActiveProductIdAsync(string slug, CancellationToken cancellationToken)
    {
        var id = await db.Products
            .Where(p => p.Slug == slug && p.IsActive)
            .Select(p => (Guid?)p.Id)
            .FirstOrDefaultAsync(cancellationToken);
        return id ?? throw new NotFoundException("Product", slug);
    }
}
