using ShopFlow.Application.Catalog;

namespace ShopFlow.Application.Tests.Catalog;

public class AdminProductValidatorTests
{
    private readonly CreateProductRequestValidator _validator = new();

    private static CreateProductRequest Request(string? imageUrl = null, decimal price = 100m, decimal? listPrice = null, string? brand = null) =>
        new("Mouse", null, "A mouse", price, 5, Guid.NewGuid(), imageUrl, brand, listPrice);

    [Theory]
    [InlineData("https://cdn.example.com/mouse.jpg")]
    [InlineData("http://example.com/a.png")]
    [InlineData("/images/products/mouse.jpg")]
    public void Validate_WithAbsoluteOrSiteRelativeImageUrl_IsValid(string url)
    {
        _validator.Validate(Request(imageUrl: url)).IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData("//evil.example.com/a.jpg")]
    [InlineData("javascript:alert(1)")]
    [InlineData("ftp://example.com/a.jpg")]
    [InlineData("images/mouse.jpg")]
    [InlineData("/images\\mouse.jpg")]
    public void Validate_WithUnsafeOrRelativeImageUrl_IsInvalid(string url)
    {
        var result = _validator.Validate(Request(imageUrl: url));

        result.Errors.ShouldContain(e => e.PropertyName == "ImageUrl");
    }

    [Theory]
    [InlineData(100)]
    [InlineData(90)]
    public void Validate_WithListPriceNotAbovePrice_IsInvalid(decimal listPrice)
    {
        var result = _validator.Validate(Request(price: 100m, listPrice: listPrice));

        result.Errors.ShouldContain(e => e.PropertyName == "ListPrice");
    }

    [Fact]
    public void Validate_WithListPriceAbovePrice_IsValid()
    {
        _validator.Validate(Request(price: 100m, listPrice: 120m)).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void Validate_WithTooLongBrand_IsInvalid()
    {
        var result = _validator.Validate(Request(brand: new string('b', 101)));

        result.Errors.ShouldContain(e => e.PropertyName == "Brand");
    }
}
