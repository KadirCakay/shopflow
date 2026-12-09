using FluentValidation;
using ShopFlow.Application.Common.Models;
using ShopFlow.Domain.Reviews;

namespace ShopFlow.Application.Reviews;

internal sealed class CreateReviewRequestValidator : AbstractValidator<CreateReviewRequest>
{
    public const int CommentMinLength = 10;

    public CreateReviewRequestValidator()
    {
        RuleFor(r => r.Rating).InclusiveBetween(Review.MinRating, Review.MaxRating);
        RuleFor(r => r.Title).MaximumLength(Review.TitleMaxLength);
        RuleFor(r => r.Comment)
            .NotEmpty()
            .Must(c => c.Trim().Length >= CommentMinLength)
            .WithMessage($"Comment must be at least {CommentMinLength} characters.")
            .MaximumLength(Review.CommentMaxLength);
    }
}

internal sealed class ReviewQueryValidator : AbstractValidator<ReviewQuery>
{
    public const int MaxPageSize = 50;

    public ReviewQueryValidator()
    {
        RuleFor(q => q.Sort)
            .Must(s => s is null || ReviewSort.All.Contains(s))
            .WithMessage($"Sort must be one of: {string.Join(", ", ReviewSort.All)}.");
        RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        RuleFor(q => q.PageSize).InclusiveBetween(1, MaxPageSize);
    }
}
