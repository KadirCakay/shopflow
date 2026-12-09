namespace ShopFlow.Application.Auth;

/// <summary>
/// Authentication use cases. The implementation lives in Infrastructure because it depends on
/// ASP.NET Core Identity (password hashing, user store) and JWT signing.
/// </summary>
public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);

    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken);

    Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken cancellationToken);

    Task<UserDto> GetUserAsync(Guid userId, CancellationToken cancellationToken);
}
