using FluentValidation;
using ShopFlow.Application.Common.Models;
using ShopFlow.Domain.Catalog;
using ShopFlow.Domain.Common;

namespace ShopFlow.Application.Catalog;

internal static class ProductRules
{
    public const decimal MaxPrice = 10_000_000m;
    public const int MaxStock = 1_000_000;

    public static void ApplyCommonRules<T>(
        AbstractValidator<T> validator,
        Func<T, string> name,
        Func<T, string?> slug,
        Func<T, string> description,
        Func<T, decimal> price,
        Func<T, Guid> categoryId,
        Func<T, string?> imageUrl)
    {
        validator.RuleFor(x => name(x)).NotEmpty().MaximumLength(Product.NameMaxLength).OverridePropertyName("Name");
        validator.RuleFor(x => slug(x))
            .Must(Slug.IsValid)
            .When(x => slug(x) is not null)
            .WithMessage("Slug may contain only lowercase letters, digits and single dashes.")
            .OverridePropertyName("Slug");
        validator.RuleFor(x => description(x)).NotNull().MaximumLength(Product.DescriptionMaxLength).OverridePropertyName("Description");
        validator.RuleFor(x => price(x))
            .GreaterThanOrEqualTo(0)
            .LessThanOrEqualTo(MaxPrice)
            .PrecisionScale(18, 2, ignoreTrailingZeros: true)
            .OverridePropertyName("Price");
        validator.RuleFor(x => categoryId(x)).NotEmpty().OverridePropertyName("CategoryId");
        validator.RuleFor(x => imageUrl(x))
            .MaximumLength(Product.ImageUrlMaxLength)
            .Must(url => Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            .When(x => !string.IsNullOrWhiteSpace(imageUrl(x)))
            .WithMessage("Image URL must be an absolute http(s) URL.")
            .OverridePropertyName("ImageUrl");
    }
}

internal sealed class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductRequestValidator()
    {
        ProductRules.ApplyCommonRules(this, r => r.Name, r => r.Slug, r => r.Description, r => r.Price, r => r.CategoryId, r => r.ImageUrl);
        RuleFor(r => r.StockQuantity).InclusiveBetween(0, ProductRules.MaxStock);
    }
}

internal sealed class UpdateProductRequestValidator : AbstractValidator<UpdateProductRequest>
{
    public UpdateProductRequestValidator() =>
        ProductRules.ApplyCommonRules(this, r => r.Name, r => r.Slug, r => r.Description, r => r.Price, r => r.CategoryId, r => r.ImageUrl);
}

internal sealed class UpdateStockRequestValidator : AbstractValidator<UpdateStockRequest>
{
    public UpdateStockRequestValidator() =>
        RuleFor(r => r.StockQuantity).InclusiveBetween(0, ProductRules.MaxStock);
}

internal sealed class AdminProductQueryValidator : AbstractValidator<AdminProductQuery>
{
    public AdminProductQueryValidator()
    {
        RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        RuleFor(q => q.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
        RuleFor(q => q.Search).MaximumLength(ProductQueryValidator.SearchMaxLength);
    }
}
