using ShopFlow.Domain.Catalog;
using ShopFlow.Domain.Common;

namespace ShopFlow.Domain.Tests.Catalog;

public class ProductTests
{
    private static Product CreateProduct(decimal price = 100m, int stock = 10) =>
        new("Test Product", "test-product", "Description", price, stock, Guid.NewGuid());

    [Fact]
    public void Constructor_WithValidData_CreatesActiveProduct()
    {
        var product = CreateProduct();

        product.IsActive.ShouldBeTrue();
        product.Price.ShouldBe(100m);
        product.StockQuantity.ShouldBe(10);
    }

    [Fact]
    public void Constructor_WithNegativePrice_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() => CreateProduct(price: -1m));
    }

    [Fact]
    public void Constructor_WithNegativeStock_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() => CreateProduct(stock: -1));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Not A Slug")]
    [InlineData("double--dash")]
    [InlineData("-leading")]
    public void Constructor_WithInvalidSlug_ThrowsDomainException(string slug)
    {
        Should.Throw<DomainException>(() =>
            new Product("Name", slug, "Description", 10m, 1, Guid.NewGuid()));
    }

    [Fact]
    public void Constructor_WithEmptyCategory_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() =>
            new Product("Name", "name", "Description", 10m, 1, Guid.Empty));
    }

    [Fact]
    public void ChangePrice_WithNegativePrice_ThrowsDomainException()
    {
        var product = CreateProduct();

        Should.Throw<DomainException>(() => product.ChangePrice(-0.01m));
        product.Price.ShouldBe(100m);
    }

    [Fact]
    public void ChangePrice_WithValidPrice_UpdatesPrice()
    {
        var product = CreateProduct();

        product.ChangePrice(79.99m);

        product.Price.ShouldBe(79.99m);
    }

    [Fact]
    public void DecreaseStock_WhenQuantityIsAvailable_ReducesStock()
    {
        var product = CreateProduct(stock: 5);

        product.DecreaseStock(5);

        product.StockQuantity.ShouldBe(0);
        product.IsInStock.ShouldBeFalse();
    }

    [Fact]
    public void DecreaseStock_WhenQuantityExceedsStock_ThrowsDomainException()
    {
        var product = CreateProduct(stock: 2);

        var ex = Should.Throw<DomainException>(() => product.DecreaseStock(3));

        ex.Message.ShouldContain("Insufficient stock");
        product.StockQuantity.ShouldBe(2);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void DecreaseStock_WithNonPositiveQuantity_ThrowsDomainException(int quantity)
    {
        var product = CreateProduct();

        Should.Throw<DomainException>(() => product.DecreaseStock(quantity));
    }

    [Fact]
    public void IncreaseStock_WithPositiveQuantity_AddsStock()
    {
        var product = CreateProduct(stock: 1);

        product.IncreaseStock(4);

        product.StockQuantity.ShouldBe(5);
    }

    [Fact]
    public void IncreaseStock_WithNonPositiveQuantity_ThrowsDomainException()
    {
        var product = CreateProduct();

        Should.Throw<DomainException>(() => product.IncreaseStock(0));
    }

    [Fact]
    public void SetStock_WithNegativeQuantity_ThrowsDomainException()
    {
        var product = CreateProduct();

        Should.Throw<DomainException>(() => product.SetStock(-1));
    }

    [Fact]
    public void Deactivate_ThenActivate_TogglesIsActive()
    {
        var product = CreateProduct();

        product.Deactivate();
        product.IsActive.ShouldBeFalse();

        product.Activate();
        product.IsActive.ShouldBeTrue();
    }
}
