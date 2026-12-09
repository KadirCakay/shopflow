using ShopFlow.Application.Common.Exceptions;
using ShopFlow.Application.Common.Interfaces;
using ShopFlow.Infrastructure.Identity;

namespace ShopFlow.Api.Services;

/// <summary>Reads the user from the claims of the validated JWT ("sub", "email", "name").</summary>
internal sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid? UserId =>
        Guid.TryParse(httpContextAccessor.HttpContext?.User.FindFirst(AuthClaimTypes.Subject)?.Value, out var id) ? id : null;

    public string? Email => httpContextAccessor.HttpContext?.User.FindFirst(AuthClaimTypes.Email)?.Value;

    public string? FullName => httpContextAccessor.HttpContext?.User.FindFirst(AuthClaimTypes.Name)?.Value;

    public bool IsAuthenticated => httpContextAccessor.HttpContext?.User.Identity?.IsAuthenticated == true;

    public Guid RequiredUserId => UserId ?? throw new UnauthorizedException("Authentication is required.");
}
