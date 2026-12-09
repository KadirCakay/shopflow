using NSubstitute;
using ShopFlow.Application.Catalog;
using ShopFlow.Application.Common.Interfaces;
using ShopFlow.Application.Tests.TestSupport;

namespace ShopFlow.Application.Tests.Catalog;

public class CatalogCacheTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed record Value(string Text);

    [Fact]
    public async Task GetOrCreateAsync_SecondCall_DoesNotRunTheFactory()
    {
        var sut = new CatalogCache(new InMemoryCacheService());
        var calls = 0;
        Task<Value> Factory(CancellationToken _) => Task.FromResult(new Value($"call {++calls}"));

        var first = await sut.GetOrCreateAsync("key", Factory, Ct);
        var second = await sut.GetOrCreateAsync("key", Factory, Ct);

        first.Text.ShouldBe("call 1");
        second.Text.ShouldBe("call 1");
        calls.ShouldBe(1);
    }

    [Fact]
    public async Task InvalidateAsync_MakesEveryOldEntryUnreachable()
    {
        var sut = new CatalogCache(new InMemoryCacheService());
        var calls = 0;
        Task<Value> Factory(CancellationToken _) => Task.FromResult(new Value($"call {++calls}"));
        await sut.GetOrCreateAsync("a", Factory, Ct);
        await sut.GetOrCreateAsync("b", Factory, Ct);

        await sut.InvalidateAsync(Ct);
        var a = await sut.GetOrCreateAsync("a", Factory, Ct);
        var b = await sut.GetOrCreateAsync("b", Factory, Ct);

        a.Text.ShouldBe("call 3");
        b.Text.ShouldBe("call 4");
    }

    [Fact]
    public async Task GetOrCreateAsync_WhenCacheIsUnavailable_StillReturnsFreshValue()
    {
        // A cache that misses every time, like RedisCacheService does while Redis is down.
        var unavailable = Substitute.For<ICacheService>();
        unavailable.GetAsync<Value>(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((Value?)null);
        var sut = new CatalogCache(unavailable);

        var result = await sut.GetOrCreateAsync("key", _ => Task.FromResult(new Value("from database")), Ct);

        result.Text.ShouldBe("from database");
    }

    [Fact]
    public void ProductListName_IgnoresSearchCaseAndSurroundingSpaces()
    {
        var a = CatalogCache.ProductListName(new ProductQuery { Search = "  Laptop " });
        var b = CatalogCache.ProductListName(new ProductQuery { Search = "laptop" });
        var c = CatalogCache.ProductListName(new ProductQuery { Search = "laptop", Page = 2 });

        a.ShouldBe(b);
        c.ShouldNotBe(b);
    }
}
