using ShopFlow.Domain.Common;

namespace ShopFlow.Domain.Catalog;

/// <summary>
/// A sellable product. All state changes go through methods that enforce the rules
/// (no negative price, no negative stock), so an invalid product can never be saved.
/// </summary>
public sealed class Product : Entity, IHasTimestamps
{
    public const int NameMaxLength = 200;
    public const int DescriptionMaxLength = 4000;
    public const int ImageUrlMaxLength = 500;
    public const int BrandMaxLength = 100;

    public Product(
        string name,
        string slug,
        string description,
        decimal price,
        int stockQuantity,
        Guid categoryId,
        string? imageUrl = null,
        string? brand = null,
        decimal? listPrice = null)
    {
        SetDetails(name, slug, description, categoryId, imageUrl, brand);
        ChangePrice(price, listPrice);
        StockQuantity = EnsureValidStock(stockQuantity);
        IsActive = true;
    }

    // Required by EF Core for materialization.
    private Product()
    {
    }

    public string Name { get; private set; } = null!;

    public string Slug { get; private set; } = null!;

    public string Description { get; private set; } = null!;

    public decimal Price { get; private set; }

    /// <summary>
    /// The original price, shown struck through next to <see cref="Price"/> while the product is discounted.
    /// Null when there is no discount; otherwise always greater than <see cref="Price"/>.
    /// </summary>
    public decimal? ListPrice { get; private set; }

    public string? Brand { get; private set; }

    public int StockQuantity { get; private set; }

    public Guid CategoryId { get; private set; }

    public Category? Category { get; private set; }

    public string? ImageUrl { get; private set; }

    public bool IsActive { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    /// <summary>
    /// Optimistic concurrency token. Mapped to PostgreSQL's system column <c>xmin</c>, which
    /// changes on every UPDATE. EF Core adds "WHERE xmin = @original" to updates; if another
    /// transaction changed the row first, no row matches and a DbUpdateConcurrencyException is thrown.
    /// </summary>
    public uint Version { get; private set; }

    public bool IsInStock => StockQuantity > 0;

    public bool IsDiscounted => ListPrice is not null;

    public void UpdateDetails(string name, string slug, string description, Guid categoryId, string? imageUrl, string? brand) =>
        SetDetails(name, slug, description, categoryId, imageUrl, brand);

    /// <summary>
    /// Sets the selling price and, for a discount, the original list price. Both change together so the
    /// rule "list price &gt; price" can never be broken by changing one of them. Pass no list price to end a discount.
    /// </summary>
    public void ChangePrice(decimal newPrice, decimal? listPrice = null)
    {
        Guard.NotNegative(newPrice, "Price");
        if (listPrice is { } original && original <= newPrice)
        {
            throw new DomainException("List price must be greater than the price; leave it empty when there is no discount.");
        }

        Price = newPrice;
        ListPrice = listPrice;
    }

    public void DecreaseStock(int quantity)
    {
        Guard.Positive(quantity, "Quantity");
        if (quantity > StockQuantity)
        {
            throw new DomainException(
                $"Insufficient stock for '{Name}'. Requested {quantity}, available {StockQuantity}.");
        }

        StockQuantity -= quantity;
    }

    public void IncreaseStock(int quantity)
    {
        Guard.Positive(quantity, "Quantity");
        StockQuantity += quantity;
    }

    /// <summary>Sets the absolute stock level (admin stock adjustment).</summary>
    public void SetStock(int quantity) => StockQuantity = EnsureValidStock(quantity);

    /// <summary>Soft delete: the product disappears from the catalog but old orders still reference it.</summary>
    public void Deactivate() => IsActive = false;

    public void Activate() => IsActive = true;

    private static int EnsureValidStock(int quantity) =>
        quantity < 0 ? throw new DomainException("Stock quantity cannot be negative.") : quantity;

    private void SetDetails(string name, string slug, string description, Guid categoryId, string? imageUrl, string? brand)
    {
        if (categoryId == Guid.Empty)
        {
            throw new DomainException("Category is required.");
        }

        Name = Guard.NotEmpty(name, nameof(Name), NameMaxLength);
        Slug = Common.Slug.Ensure(slug);
        var trimmedDescription = (description ?? string.Empty).Trim();
        Description = trimmedDescription.Length <= DescriptionMaxLength
            ? trimmedDescription
            : throw new DomainException($"Description must be at most {DescriptionMaxLength} characters.");
        CategoryId = categoryId;
        ImageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim();
        Brand = string.IsNullOrWhiteSpace(brand) ? null : Guard.NotEmpty(brand, nameof(Brand), BrandMaxLength);
    }
}
