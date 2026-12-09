using ShopFlow.Domain.Common;

namespace ShopFlow.Domain.Tests.Common;

public class SlugTests
{
    [Theory]
    [InlineData("Wireless Mouse M2", "wireless-mouse-m2")]
    [InlineData("  Home & Living  ", "home-living")]
    [InlineData("Çalışma Masası", "calisma-masasi")]
    [InlineData("İstanbul Şehir Güzeli", "istanbul-sehir-guzeli")]
    [InlineData("Sleeping Bag -5°C", "sleeping-bag-5-c")]
    public void FromText_ProducesUrlFriendlySlug(string text, string expected)
    {
        Slug.FromText(text).ShouldBe(expected);
    }

    [Theory]
    [InlineData("valid-slug", true)]
    [InlineData("abc123", true)]
    [InlineData("Upper", false)]
    [InlineData("trailing-", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsValid_ChecksFormat(string? slug, bool expected)
    {
        Slug.IsValid(slug).ShouldBe(expected);
    }
}
