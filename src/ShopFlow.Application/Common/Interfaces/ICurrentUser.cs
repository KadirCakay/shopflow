namespace ShopFlow.Application.Common.Interfaces;

/// <summary>The authenticated user of the current request (implemented in the API layer from the JWT claims).</summary>
public interface ICurrentUser
{
    Guid? UserId { get; }

    bool IsAuthenticated { get; }

    string? Email { get; }

    string? FullName { get; }

    /// <summary>The user id, or an <see cref="Exceptions.UnauthorizedException"/> when nobody is signed in.</summary>
    Guid RequiredUserId { get; }
}
