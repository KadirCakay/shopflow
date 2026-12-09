using ShopFlow.Domain.Carts;
using ShopFlow.Domain.Common;

namespace ShopFlow.Domain.Tests.Carts;

public class CartTests
{
    private readonly Cart _cart = new(Guid.NewGuid());
    private readonly Guid _productId = Guid.NewGuid();

    [Fact]
    public void AddItem_SameProductTwice_IncreasesQuantityInsteadOfAddingLine()
    {
        _cart.AddItem(_productId, 2);
        _cart.AddItem(_productId, 3);

        _cart.Items.ShouldHaveSingleItem().Quantity.ShouldBe(5);
    }

    [Fact]
    public void AddItem_DifferentProducts_CreatesSeparateLines()
    {
        _cart.AddItem(_productId, 1);
        _cart.AddItem(Guid.NewGuid(), 1);

        _cart.Items.Count.ShouldBe(2);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AddItem_WithNonPositiveQuantity_ThrowsDomainException(int quantity)
    {
        Should.Throw<DomainException>(() => _cart.AddItem(_productId, quantity));
    }

    [Fact]
    public void AddItem_ExceedingPerItemLimit_ThrowsDomainException()
    {
        _cart.AddItem(_productId, Cart.MaxQuantityPerItem);

        Should.Throw<DomainException>(() => _cart.AddItem(_productId, 1));
        _cart.QuantityOf(_productId).ShouldBe(Cart.MaxQuantityPerItem);
    }

    [Fact]
    public void UpdateQuantity_ForExistingItem_SetsQuantity()
    {
        _cart.AddItem(_productId, 5);

        _cart.UpdateQuantity(_productId, 1);

        _cart.QuantityOf(_productId).ShouldBe(1);
    }

    [Fact]
    public void UpdateQuantity_ForMissingItem_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() => _cart.UpdateQuantity(_productId, 1));
    }

    [Fact]
    public void RemoveItem_RemovesLine()
    {
        _cart.AddItem(_productId, 1);

        _cart.RemoveItem(_productId).ShouldBeTrue();
        _cart.IsEmpty.ShouldBeTrue();
        _cart.RemoveItem(_productId).ShouldBeFalse();
    }

    [Fact]
    public void Clear_RemovesAllLines()
    {
        _cart.AddItem(_productId, 1);
        _cart.AddItem(Guid.NewGuid(), 2);

        _cart.Clear();

        _cart.IsEmpty.ShouldBeTrue();
    }
}
