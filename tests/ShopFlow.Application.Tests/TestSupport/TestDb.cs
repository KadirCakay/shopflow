using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using NSubstitute;
using ShopFlow.Domain.Catalog;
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
        bool active = true)
    {
        var product = new Product(name, Domain.Common.Slug.FromText(name), $"{name} description", price, stock, category.Id);
        if (!active)
        {
            product.Deactivate();
        }

        db.Products.Add(product);
        await db.SaveChangesAsync();
        return product;
    }
}
