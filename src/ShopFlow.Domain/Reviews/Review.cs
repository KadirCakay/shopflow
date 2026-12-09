using ShopFlow.Domain.Common;

namespace ShopFlow.Domain.Reviews;

/// <summary>
/// A customer's rating (1–5 stars) and comment for a product. Who may review (only buyers, once per
/// product) is decided by the application layer, which can see orders; this class guards the review itself.
/// </summary>
public sealed class Review : Entity
{
    public const int MinRating = 1;
    public const int MaxRating = 5;
    public const int TitleMaxLength = 120;
    public const int CommentMaxLength = 2000;
    public const int AuthorNameMaxLength = 60;

    public Review(Guid productId, Guid userId, string authorName, int rating, string? title, string comment, DateTime utcNow)
    {
        if (productId == Guid.Empty)
        {
            throw new DomainException("Product is required.");
        }

        if (userId == Guid.Empty)
        {
            throw new DomainException("User is required.");
        }

        if (rating is < MinRating or > MaxRating)
        {
            throw new DomainException($"Rating must be between {MinRating} and {MaxRating}.");
        }

        ProductId = productId;
        UserId = userId;
        AuthorName = Guard.NotEmpty(authorName, nameof(AuthorName), AuthorNameMaxLength);
        Rating = rating;
        Title = string.IsNullOrWhiteSpace(title) ? null : Guard.NotEmpty(title, nameof(Title), TitleMaxLength);
        Comment = Guard.NotEmpty(comment, nameof(Comment), CommentMaxLength);
        CreatedAt = Guard.Utc(utcNow, nameof(CreatedAt));
    }

    // Required by EF Core for materialization.
    private Review()
    {
    }

    public Guid ProductId { get; private set; }

    public Guid UserId { get; private set; }

    /// <summary>Public name shown with the review, e.g. "Ada L." (see <see cref="ToAuthorName"/>).</summary>
    public string AuthorName { get; private set; } = null!;

    public int Rating { get; private set; }

    public string? Title { get; private set; }

    public string Comment { get; private set; } = null!;

    public DateTime CreatedAt { get; private set; }

    /// <summary>
    /// Reviews are public, so only the first name and the initial of the last name are shown:
    /// "Ada Lovelace" → "Ada L.", "Ada" → "Ada".
    /// </summary>
    public static string ToAuthorName(string fullName)
    {
        var parts = (fullName ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var name = parts.Length switch
        {
            0 => "Customer",
            1 => parts[0],
            _ => $"{parts[0]} {char.ToUpperInvariant(parts[^1][0])}.",
        };
        return name.Length <= AuthorNameMaxLength ? name : name[..AuthorNameMaxLength];
    }
}
