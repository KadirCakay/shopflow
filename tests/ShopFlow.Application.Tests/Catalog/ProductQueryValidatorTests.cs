using ShopFlow.Application.Catalog;

namespace ShopFlow.Application.Tests.Catalog;

public class ProductQueryValidatorTests
{
    private readonly ProductQueryValidator _validator = new();

    [Fact]
    public void Validate_DefaultQuery_IsValid()
    {
        _validator.Validate(new ProductQuery()).IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public void Validate_WithInvalidPaging_IsInvalid(int page, int pageSize)
    {
        _validator.Validate(new ProductQuery { Page = page, PageSize = pageSize }).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void Validate_WhenMaxPriceBelowMinPrice_IsInvalid()
    {
        var result = _validator.Validate(new ProductQuery { MinPrice = 100m, MaxPrice = 50m });

        result.Errors.ShouldContain(e => e.PropertyName == nameof(ProductQuery.MaxPrice));
    }

    [Fact]
    public void Validate_WithUnknownSort_IsInvalid()
    {
        _validator.Validate(new ProductQuery { Sort = "random" }).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void Validate_WithNegativeMinPrice_IsInvalid()
    {
        _validator.Validate(new ProductQuery { MinPrice = -1m }).IsValid.ShouldBeFalse();
    }
}
