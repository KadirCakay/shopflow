using ShopFlow.Application.Common.Models;

namespace ShopFlow.Application.Reviews;

public sealed record ReviewDto(Guid Id, string AuthorName, int Rating, string? Title, string Comment, DateTime CreatedAt);

/// <summary>Star distribution of a product: <c>Distribution[0]</c> is the number of 1-star reviews, <c>[4]</c> of 5-star ones.</summary>
public sealed record ReviewSummaryDto(double Average, int Count, IReadOnlyList<int> Distribution);

public sealed record ProductReviewsDto(ReviewSummaryDto Summary, PagedResult<ReviewDto> Reviews);

public sealed record CreateReviewRequest(int Rating, string? Title, string Comment);

/// <summary>Whether the signed-in user may review a product, and if not, why (<see cref="ReviewEligibilityReasons"/>).</summary>
public sealed record ReviewEligibilityDto(bool CanReview, string? Reason);

public static class ReviewEligibilityReasons
{
    public const string NotPurchased = "not_purchased";
    public const string AlreadyReviewed = "already_reviewed";
}

public static class ReviewSort
{
    public const string Newest = "newest";
    public const string Highest = "highest";
    public const string Lowest = "lowest";

    public static readonly IReadOnlyList<string> All = [Newest, Highest, Lowest];
}

public sealed record ReviewQuery
{
    public string? Sort { get; init; }

    public int Page { get; init; } = Paging.DefaultPage;

    public int PageSize { get; init; } = 10;
}
