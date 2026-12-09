using ShopFlow.Domain.Common;

namespace ShopFlow.Domain.Catalog;

/// <summary>A product category. Categories form a tree through <see cref="ParentId"/>.</summary>
public sealed class Category : Entity
{
    public const int NameMaxLength = 100;

    private readonly List<Category> _children = [];

    public Category(string name, string slug, Guid? parentId = null)
    {
        Name = Guard.NotEmpty(name, nameof(Name), NameMaxLength);
        Slug = Common.Slug.Ensure(slug);
        ParentId = parentId;
    }

    // Required by EF Core for materialization.
    private Category()
    {
    }

    public string Name { get; private set; } = null!;

    public string Slug { get; private set; } = null!;

    public Guid? ParentId { get; private set; }

    public IReadOnlyCollection<Category> Children => _children;

    public void Rename(string name, string slug)
    {
        Name = Guard.NotEmpty(name, nameof(Name), NameMaxLength);
        Slug = Common.Slug.Ensure(slug);
    }
}
