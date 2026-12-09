using FluentValidation;
using ShopFlow.Application.Catalog;
using ShopFlow.Application.Common.Exceptions;
using ShopFlow.Application.Reviews;
using ShopFlow.Application.Tests.TestSupport;
using ShopFlow.Domain.Catalog;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Application.Tests.Reviews;

public class ReviewServiceTests : IAsyncLifetime
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly AppDbContext _db = TestDb.Create();
    private readonly InMemoryCacheService _cacheStore = new();
    private Product _mouse = null!;
    private ReviewService _sut = null!;

    public async ValueTask InitializeAsync()
    {
        var category = await _db.AddCategoryAsync("Electronics");
        _mouse = await _db.AddProductAsync(category, "Wireless Mouse");
        _sut = new ReviewService(
            _db,
            FakeCurrentUser.For(_userId),
            new CatalogCache(_cacheStore),
            TestDb.Clock(),
            new CreateReviewRequestValidator(),
            new ReviewQueryValidator());
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task CreateAsync_WhenUserBoughtTheProduct_SavesReviewWithShortAuthorName()
    {
        await _db.AddOrderAsync(_userId, _mouse);

        var review = await _sut.CreateAsync(_mouse.Slug, new CreateReviewRequest(5, "Great", "Works perfectly every day."), CancellationToken.None);

        review.AuthorName.ShouldBe("Ada L.");
        review.Rating.ShouldBe(5);
        _db.Reviews.Count().ShouldBe(1);
    }

    [Fact]
    public async Task CreateAsync_WhenUserNeverBoughtTheProduct_ThrowsConflict()
    {
        await Should.ThrowAsync<ConflictException>(() =>
            _sut.CreateAsync(_mouse.Slug, new CreateReviewRequest(5, null, "Works perfectly every day."), CancellationToken.None));
    }

    [Fact]
    public async Task CreateAsync_WhenOrderIsNotPaid_ThrowsConflict()
    {
        await _db.AddOrderAsync(_userId, _mouse, paid: false);

        await Should.ThrowAsync<ConflictException>(() =>
            _sut.CreateAsync(_mouse.Slug, new CreateReviewRequest(5, null, "Works perfectly every day."), CancellationToken.None));
    }

    [Fact]
    public async Task CreateAsync_WhenAlreadyReviewed_ThrowsConflict()
    {
        await _db.AddOrderAsync(_userId, _mouse);
        await _sut.CreateAsync(_mouse.Slug, new CreateReviewRequest(5, null, "Works perfectly every day."), CancellationToken.None);

        await Should.ThrowAsync<ConflictException>(() =>
            _sut.CreateAsync(_mouse.Slug, new CreateReviewRequest(1, null, "Changed my mind about it."), CancellationToken.None));
    }

    [Fact]
    public async Task CreateAsync_InvalidatesCatalogCache()
    {
        await _db.AddOrderAsync(_userId, _mouse);
        var versionBefore = await _cacheStore.GetCounterAsync(CatalogCache.VersionKey, CancellationToken.None);

        await _sut.CreateAsync(_mouse.Slug, new CreateReviewRequest(4, null, "Works perfectly every day."), CancellationToken.None);

        (await _cacheStore.GetCounterAsync(CatalogCache.VersionKey, CancellationToken.None)).ShouldBe(versionBefore + 1);
    }

    [Theory]
    [InlineData(0, "Long enough comment")]
    [InlineData(6, "Long enough comment")]
    [InlineData(5, "Too short")]
    public async Task CreateAsync_WithInvalidRequest_ThrowsValidationException(int rating, string comment)
    {
        await Should.ThrowAsync<ValidationException>(() =>
            _sut.CreateAsync(_mouse.Slug, new CreateReviewRequest(rating, null, comment), CancellationToken.None));
    }

    [Fact]
    public async Task CreateAsync_ForUnknownProduct_ThrowsNotFound()
    {
        await Should.ThrowAsync<NotFoundException>(() =>
            _sut.CreateAsync("no-such-product", new CreateReviewRequest(5, null, "Works perfectly every day."), CancellationToken.None));
    }

    [Fact]
    public async Task GetEligibilityAsync_ReportsWhyUserCannotReview()
    {
        (await _sut.GetEligibilityAsync(_mouse.Slug, CancellationToken.None))
            .ShouldBe(new ReviewEligibilityDto(false, ReviewEligibilityReasons.NotPurchased));

        await _db.AddOrderAsync(_userId, _mouse);
        (await _sut.GetEligibilityAsync(_mouse.Slug, CancellationToken.None)).ShouldBe(new ReviewEligibilityDto(true, null));

        await _db.AddReviewAsync(_mouse, 5, _userId);
        (await _sut.GetEligibilityAsync(_mouse.Slug, CancellationToken.None))
            .ShouldBe(new ReviewEligibilityDto(false, ReviewEligibilityReasons.AlreadyReviewed));
    }

    [Fact]
    public async Task GetForProductAsync_ReturnsSummaryWithStarDistribution()
    {
        await _db.AddReviewAsync(_mouse, 5);
        await _db.AddReviewAsync(_mouse, 5);
        await _db.AddReviewAsync(_mouse, 4);
        await _db.AddReviewAsync(_mouse, 1);

        var result = await _sut.GetForProductAsync(_mouse.Slug, new ReviewQuery(), CancellationToken.None);

        result.Summary.Count.ShouldBe(4);
        result.Summary.Average.ShouldBe(3.75);
        result.Summary.Distribution.ShouldBe([1, 0, 0, 1, 2]);
        result.Reviews.TotalCount.ShouldBe(4);
    }

    [Fact]
    public async Task GetForProductAsync_WithoutReviews_ReturnsEmptySummary()
    {
        var result = await _sut.GetForProductAsync(_mouse.Slug, new ReviewQuery(), CancellationToken.None);

        result.Summary.ShouldBe(new ReviewSummaryDto(0, 0, [0, 0, 0, 0, 0]), new ReviewSummaryComparer());
        result.Reviews.Items.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(ReviewSort.Newest, new[] { 3, 5, 1 })]
    [InlineData(ReviewSort.Highest, new[] { 5, 3, 1 })]
    [InlineData(ReviewSort.Lowest, new[] { 1, 3, 5 })]
    public async Task GetForProductAsync_SortsReviews(string sort, int[] expectedRatings)
    {
        await _db.AddReviewAsync(_mouse, 1, createdAt: TestDb.Now.AddDays(-3));
        await _db.AddReviewAsync(_mouse, 5, createdAt: TestDb.Now.AddDays(-2));
        await _db.AddReviewAsync(_mouse, 3, createdAt: TestDb.Now.AddDays(-1));

        var result = await _sut.GetForProductAsync(_mouse.Slug, new ReviewQuery { Sort = sort }, CancellationToken.None);

        result.Reviews.Items.Select(r => r.Rating).ShouldBe(expectedRatings);
    }

    [Fact]
    public async Task GetForProductAsync_WithUnknownSort_ThrowsValidationException()
    {
        await Should.ThrowAsync<ValidationException>(() =>
            _sut.GetForProductAsync(_mouse.Slug, new ReviewQuery { Sort = "random" }, CancellationToken.None));
    }

    private sealed class ReviewSummaryComparer : IEqualityComparer<ReviewSummaryDto>
    {
        public bool Equals(ReviewSummaryDto? x, ReviewSummaryDto? y) =>
            x is not null && y is not null && x.Average.Equals(y.Average) && x.Count == y.Count && x.Distribution.SequenceEqual(y.Distribution);

        public int GetHashCode(ReviewSummaryDto obj) => obj.Count;
    }
}
