using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopFlow.Application.Reviews;

namespace ShopFlow.Api.Controllers;

[ApiController]
[Route("api/products/{slug}/reviews")]
public sealed class ReviewsController(ReviewService reviews) : ControllerBase
{
    /// <summary>Rating summary (average, count, star distribution) and one page of reviews.</summary>
    [HttpGet(Name = "GetProductReviews")]
    [ProducesResponseType<ProductReviewsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ProductReviewsDto> GetAsync(string slug, [FromQuery] ReviewQuery query, CancellationToken cancellationToken) =>
        await reviews.GetForProductAsync(slug, query, cancellationToken);

    /// <summary>Whether the signed-in customer may review the product (bought it and has not reviewed it yet).</summary>
    [HttpGet("eligibility")]
    [Authorize]
    [ProducesResponseType<ReviewEligibilityDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ReviewEligibilityDto> GetEligibilityAsync(string slug, CancellationToken cancellationToken) =>
        await reviews.GetEligibilityAsync(slug, cancellationToken);

    /// <summary>Writes a review. Only buyers of the product can review it, once (409 otherwise).</summary>
    [HttpPost]
    [Authorize]
    [ProducesResponseType<ReviewDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReviewDto>> CreateAsync(string slug, CreateReviewRequest request, CancellationToken cancellationToken)
    {
        var review = await reviews.CreateAsync(slug, request, cancellationToken);
        return CreatedAtRoute("GetProductReviews", new { slug }, review);
    }
}
