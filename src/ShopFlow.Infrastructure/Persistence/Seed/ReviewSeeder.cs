using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Common.Security;
using ShopFlow.Domain.Reviews;
using ShopFlow.Infrastructure.Identity;

namespace ShopFlow.Infrastructure.Persistence.Seed;

/// <summary>
/// Demo reviews so that ratings, star filters and the review section have something to show. They are
/// written by demo reviewer accounts that have no password (nobody can sign in as them). The data is
/// generated from a fixed random seed, so every fresh database gets the same reviews.
/// Seeded reviews skip the "only buyers can review" rule, which the API enforces for real users.
/// </summary>
internal sealed class ReviewSeeder(AppDbContext db, UserManager<ApplicationUser> userManager, TimeProvider timeProvider) : ISeeder
{
    private const int RandomSeed = 42;
    private const int MaxReviewsPerProduct = 9;
    private const int HistoryDays = 180;

    private static readonly string[] ReviewerNames =
    [
        "Ayşe Yılmaz", "Mehmet Demir", "Elif Kaya", "Can Öztürk", "Zeynep Arslan",
        "Emre Çelik", "Selin Aydın", "Burak Şahin", "Deniz Koç", "Laura Fischer",
    ];

    /// <summary>(title, comment) pairs per star rating; index 0 holds the 1-star texts.</summary>
    private static readonly (string Title, string Comment)[][] Texts =
    [
        [
            ("Would not buy again", "Stopped working after a few days. The return was easy, but I am disappointed."),
            ("Arrived damaged", "The box was crushed and the product was damaged. I had to send it back."),
        ],
        [
            ("Disappointing", "Not quite what I expected from the photos. The quality feels a bit cheap for the price."),
            ("Below expectations", "It works, but I had a few issues in the first week. Support helped, slowly."),
        ],
        [
            ("Okay", "It is fine for the price. Nothing special, but it does what it should."),
            ("Average", "Works as described, although the finish is not as nice as in the pictures."),
            ("Mixed feelings", "Some things are great, some could be better. Delivery was fast though."),
        ],
        [
            ("Very good", "Very good overall. One small detail could be better, but I would recommend it."),
            ("Solid choice", "Good quality and a fair price. Delivery took a day longer than expected."),
            ("Happy with it", "Does the job well and looks nice. The instructions could be clearer."),
            ("Good value", "Good value for money. I compared several options and this one was the best deal."),
        ],
        [
            ("Love it", "Exactly as described and it arrived quickly. I am very happy with it."),
            ("Excellent", "Excellent quality for the price. I would definitely buy it again."),
            ("Highly recommended", "Great product that works perfectly. I have already recommended it to friends."),
            ("Better than expected", "Better than I expected. Neat packaging and fast delivery."),
            ("Perfect", "Perfect in every way. Using it every day and it still feels like new."),
        ],
    ];

    public int Order => 2;

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        if (await db.Reviews.AnyAsync(cancellationToken))
        {
            return;
        }

        var products = await db.Products
            .Where(p => p.IsActive)
            .OrderBy(p => p.Slug)
            .Select(p => p.Id)
            .ToListAsync(cancellationToken);
        if (products.Count == 0)
        {
            return;
        }

        var reviewers = new List<ApplicationUser>();
        foreach (var name in ReviewerNames)
        {
            reviewers.Add(await EnsureReviewerAsync(name));
        }

        var random = new Random(RandomSeed);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        foreach (var productId in products)
        {
            // Each product has its own "quality" so that average ratings differ between products.
            var quality = 3.2 + (random.NextDouble() * 1.7);
            var count = random.Next(0, MaxReviewsPerProduct + 1);
            foreach (var reviewer in reviewers.OrderBy(_ => random.Next()).Take(count))
            {
                var rating = Math.Clamp((int)Math.Round(quality + ((random.NextDouble() - 0.5) * 2.4)), Review.MinRating, Review.MaxRating);
                var texts = Texts[rating - 1];
                var (title, comment) = texts[random.Next(texts.Length)];
                var createdAt = now.AddDays(-random.Next(1, HistoryDays)).AddMinutes(-random.Next(0, 24 * 60));
                db.Reviews.Add(new Review(
                    productId, reviewer.Id, Review.ToAuthorName(reviewer.FullName), rating, title, comment, createdAt));
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<ApplicationUser> EnsureReviewerAsync(string fullName)
    {
        var email = $"reviewer.{Domain.Common.Slug.FromText(fullName)}@shopflow.local";
        if (await userManager.FindByEmailAsync(email) is { } existing)
        {
            return existing;
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime,
        };
        var result = await userManager.CreateAsync(user); // no password: the account cannot sign in
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Could not seed reviewer {email}: {string.Join("; ", result.Errors.Select(e => e.Description))}");
        }

        await userManager.AddToRoleAsync(user, Roles.Customer);
        return user;
    }
}
