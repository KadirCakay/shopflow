using ShopFlow.Domain.Common;
using ShopFlow.Domain.Reviews;

namespace ShopFlow.Domain.Tests.Reviews;

public class ReviewTests
{
    private static readonly DateTime Now = new(2026, 12, 5, 10, 0, 0, DateTimeKind.Utc);

    private static Review Create(int rating = 5, string? title = "Great", string comment = "Works really well.") =>
        new(Guid.NewGuid(), Guid.NewGuid(), "Ada L.", rating, title, comment, Now);

    [Fact]
    public void Constructor_WithValidData_CreatesReview()
    {
        var review = Create(rating: 4);

        review.Rating.ShouldBe(4);
        review.Title.ShouldBe("Great");
        review.CreatedAt.ShouldBe(Now);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(-1)]
    public void Constructor_WithRatingOutOfRange_ThrowsDomainException(int rating)
    {
        Should.Throw<DomainException>(() => Create(rating: rating));
    }

    [Fact]
    public void Constructor_WithEmptyComment_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() => Create(comment: "  "));
    }

    [Fact]
    public void Constructor_WithBlankTitle_StoresNoTitle()
    {
        Create(title: " ").Title.ShouldBeNull();
    }

    [Fact]
    public void Constructor_WithLocalTime_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() =>
            new Review(Guid.NewGuid(), Guid.NewGuid(), "Ada", 5, null, "Comment text", DateTime.SpecifyKind(Now, DateTimeKind.Local)));
    }

    [Fact]
    public void Constructor_WithEmptyProduct_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() => new Review(Guid.Empty, Guid.NewGuid(), "Ada", 5, null, "Comment text", Now));
    }

    [Theory]
    [InlineData("Ada Lovelace", "Ada L.")]
    [InlineData("  grace   brewster hopper ", "grace H.")]
    [InlineData("Ada", "Ada")]
    [InlineData("", "Customer")]
    [InlineData("   ", "Customer")]
    public void ToAuthorName_ShowsFirstNameAndLastInitial(string fullName, string expected)
    {
        Review.ToAuthorName(fullName).ShouldBe(expected);
    }
}
