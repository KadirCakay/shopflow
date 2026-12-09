using ShopFlow.Domain.Catalog;
using ShopFlow.Domain.Common;

namespace ShopFlow.Domain.Tests.Catalog;

public class CategoryTests
{
    [Fact]
    public void Constructor_WithParent_SetsParentId()
    {
        var parentId = Guid.NewGuid();

        var category = new Category("Laptops", "laptops", parentId);

        category.ParentId.ShouldBe(parentId);
    }

    [Fact]
    public void Constructor_WithEmptyName_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() => new Category(" ", "slug"));
    }
}
