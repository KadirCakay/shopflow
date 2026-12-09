using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using NSubstitute;
using ShopFlow.Domain.Catalog;
using ShopFlow.Domain.Orders;
using ShopFlow.Domain.Reviews;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Application.Tests.TestSupport;

/// <summary>
/// Creates the real AppDbContext on EF Core's in-memory provider. Application services run their
/// real LINQ against it, while external dependencies (clock, payment provider...) are NSubstitute mocks.
/// Database-specific behaviour (xmin concurrency, transactions, raw SQL) is covered by the
/// Testcontainers integration tests instead.
/// </summary>
internal static class TestDb
{
    public static readonly DateTime Now = new(2026, 12, 5, 10, 0, 0, DateTimeKind.Utc);

    public static TimeProvider Clock(DateTime? utcNow = null)
    {
        var clock = Substitute.For<TimeProvider>();
        clock.GetUtcNow().Returns(new DateTimeOffset(utcNow ?? Now));
        return clock;
    }

    public static AppDbContext Create(TimeProvider? clock = null)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new AppDbContext(options, clock ?? Clock());
    }

    public static async Task<Category> AddCategoryAsync(this AppDbContext db, string name, Guid? parentId = null)
    {
        var category = new Category(name, Domain.Common.Slug.FromText(name), parentId);
        db.Categories.Add(category);
        await db.SaveChangesAsync();
        return category;
    }

    public static async Task<Product> AddProductAsync(
        this AppDbContext db,
        Category category,
        string name,
        decimal price = 100m,
        int stock = 10,
        bool active = true,
        string? brand = null,
        decimal? listPrice = null)
    {
        var product = new Product(
            name, Domain.Common.Slug.FromText(name), $"{name} description", price, stock, category.Id, brand: brand, listPrice: listPrice);
        if (!active)
        {
            product.Deactivate();
        }

        db.Products.Add(product);
        await db.SaveChangesAsync();
        return product;
    }

    /// <summary>An order of one unit of <paramref name="product"/>; paid unless <paramref name="paid"/> is false.</summary>
    public static async Task<Order> AddOrderAsync(this AppDbContext db, Guid userId, Product product, bool paid = true)
    {
        var address = new ShippingAddress("Ada Lovelace", "05551234567", "Istanbul", "Kadikoy", "Moda Cd. 1", "34710");
        var order = Order.Create(
            userId,
            $"SF-{Guid.NewGuid():N}"[..20],
            address,
            Guid.NewGuid().ToString(),
            [new OrderLine(product.Id, product.Name, product.Price, 1)],
            Now);
        if (paid)
        {
            order.MarkAsPaid(Now);
        }

        db.Orders.Add(order);
        await db.SaveChangesAsync();
        return order;
    }

    public static async Task<Review> AddReviewAsync(this AppDbContext db, Product product, int rating, Guid? userId = null, DateTime? createdAt = null)
    {
        var review = new Review(product.Id, userId ?? Guid.NewGuid(), "Test U.", rating, null, "A review comment.", createdAt ?? Now);
        db.Reviews.Add(review);
        await db.SaveChangesAsync();
        return review;
    }
}
