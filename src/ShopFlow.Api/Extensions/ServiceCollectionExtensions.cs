using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using ShopFlow.Api.Middleware;
using ShopFlow.Api.OpenApi;
using ShopFlow.Api.RateLimiting;
using ShopFlow.Api.Services;
using ShopFlow.Application.Common.Interfaces;

namespace ShopFlow.Api.Extensions;

internal static class ServiceCollectionExtensions
{
    private const string InvalidValueMessage = "The value is not valid.";

    public static IServiceCollection AddApiServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Enums travel as text ("Paid"), which is readable and stable if the enum is reordered.
        services.AddControllers()
            .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        // [ApiController] answers invalid bodies (missing property, malformed JSON) itself. Its keys are
        // C# names ("Card.CardHolderName"); rewrite them to the JSON names FluentValidation errors use.
        services.Configure<ApiBehaviorOptions>(options =>
            options.InvalidModelStateResponseFactory = context =>
            {
                var modelState = new ModelStateDictionary();
                foreach (var (key, entry) in context.ModelState)
                {
                    foreach (var error in entry.Errors)
                    {
                        var message = string.IsNullOrEmpty(error.ErrorMessage) ? InvalidValueMessage : error.ErrorMessage;
                        modelState.AddModelError(ValidationKeys.ToCamelCase(key), message);
                    }
                }

                var problem = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>()
                    .CreateValidationProblemDetails(context.HttpContext, modelState);
                return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
            });
        services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();

        services.AddProblemDetails(options =>
            options.CustomizeProblemDetails = context =>
                context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier);
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddApiRateLimiting(configuration);

        return services;
    }
}
