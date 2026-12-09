using ShopFlow.Application.Common.Exceptions;
using ShopFlow.Application.Common.Interfaces;
using ShopFlow.Infrastructure.Identity;

namespace ShopFlow.Api.Services;

/// <summary>Reads the user id from the "sub" claim of the validated JWT.</summary>
internal sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid? UserId =>
        Guid.TryParse(httpContextAccessor.HttpContext?.User.FindFirst(AuthClaimTypes.Subject)?.Value, out var id) ? id : null;

    public bool IsAuthenticated => httpContextAccessor.HttpContext?.User.Identity?.IsAuthenticated == true;

    public Guid RequiredUserId => UserId ?? throw new UnauthorizedException("Authentication is required.");
}
