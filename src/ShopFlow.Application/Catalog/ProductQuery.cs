using FluentValidation;
using ShopFlow.Application.Common.Models;

namespace ShopFlow.Application.Catalog;

/// <summary>Query-string parameters of GET /api/products.</summary>
public sealed record ProductQuery
{
    public string? Search { get; init; }

    public Guid? CategoryId { get; init; }

    public decimal? MinPrice { get; init; }

    public decimal? MaxPrice { get; init; }

    public string? Sort { get; init; }

    public int Page { get; init; } = Paging.DefaultPage;

    public int PageSize { get; init; } = Paging.DefaultPageSize;
}

public static class ProductSort
{
    public const string Newest = "newest";
    public const string PriceAsc = "price_asc";
    public const string PriceDesc = "price_desc";
    public const string NameAsc = "name_asc";
    public const string NameDesc = "name_desc";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        Newest, PriceAsc, PriceDesc, NameAsc, NameDesc,
    };
}

internal sealed class ProductQueryValidator : AbstractValidator<ProductQuery>
{
    public const int SearchMaxLength = 100;

    public ProductQueryValidator()
    {
        RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        RuleFor(q => q.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
        RuleFor(q => q.Search).MaximumLength(SearchMaxLength);
        RuleFor(q => q.MinPrice).GreaterThanOrEqualTo(0).When(q => q.MinPrice.HasValue);
        RuleFor(q => q.MaxPrice).GreaterThanOrEqualTo(0).When(q => q.MaxPrice.HasValue);
        RuleFor(q => q.MaxPrice)
            .GreaterThanOrEqualTo(q => q.MinPrice)
            .When(q => q.MinPrice.HasValue && q.MaxPrice.HasValue)
            .WithMessage("'Max Price' must be greater than or equal to 'Min Price'.");
        RuleFor(q => q.Sort)
            .Must(sort => sort is null || ProductSort.All.Contains(sort))
            .WithMessage($"'Sort' must be one of: {string.Join(", ", ProductSort.All)}.");
    }
}
