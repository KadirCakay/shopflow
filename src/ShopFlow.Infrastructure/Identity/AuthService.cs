using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ShopFlow.Application.Auth;
using ShopFlow.Application.Common.Exceptions;
using ShopFlow.Application.Common.Security;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Infrastructure.Identity;

internal sealed class AuthService(
    UserManager<ApplicationUser> userManager,
    AppDbContext db,
    JwtTokenGenerator tokenGenerator,
    IOptions<JwtOptions> jwtOptions,
    TimeProvider timeProvider,
    IValidator<RegisterRequest> registerValidator,
    IValidator<LoginRequest> loginValidator,
    IValidator<RefreshRequest> refreshValidator) : IAuthService
{
    private const string InvalidCredentials = "Invalid email or password.";
    private const string InvalidRefreshToken = "The refresh token is invalid or has expired.";

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        await registerValidator.ValidateAndThrowAsync(request, cancellationToken);

        if (await userManager.FindByEmailAsync(request.Email) is not null)
        {
            throw new ConflictException("An account with this email already exists.");
        }

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            FullName = request.FullName.Trim(),
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime,
        };

        ThrowIfFailed(await userManager.CreateAsync(user, request.Password));
        ThrowIfFailed(await userManager.AddToRoleAsync(user, Roles.Customer));

        return await IssueTokensAsync(user, cancellationToken);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        await loginValidator.ValidateAndThrowAsync(request, cancellationToken);

        var user = await userManager.FindByEmailAsync(request.Email)
            ?? throw new UnauthorizedException(InvalidCredentials);

        // Identity's lockout: after too many failed attempts the account is locked for a while.
        if (await userManager.IsLockedOutAsync(user))
        {
            throw new UnauthorizedException("Account is temporarily locked because of failed login attempts.");
        }

        if (!await userManager.CheckPasswordAsync(user, request.Password))
        {
            await userManager.AccessFailedAsync(user);
            throw new UnauthorizedException(InvalidCredentials);
        }

        await userManager.ResetAccessFailedCountAsync(user);
        return await IssueTokensAsync(user, cancellationToken);
    }

    public async Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken cancellationToken)
    {
        await refreshValidator.ValidateAndThrowAsync(request, cancellationToken);

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var hash = JwtTokenGenerator.HashRefreshToken(request.RefreshToken);
        var stored = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken)
            ?? throw new UnauthorizedException(InvalidRefreshToken);

        if (stored.RevokedAt is not null)
        {
            // A rotated token was presented again: it was probably stolen. Revoke the whole family.
            await RevokeAllAsync(stored.UserId, now, cancellationToken);
            throw new UnauthorizedException(InvalidRefreshToken);
        }

        if (!stored.IsActive(now))
        {
            throw new UnauthorizedException(InvalidRefreshToken);
        }

        var user = await userManager.FindByIdAsync(stored.UserId.ToString())
            ?? throw new UnauthorizedException(InvalidRefreshToken);

        return await IssueTokensAsync(user, cancellationToken, rotated: stored);
    }

    public async Task<UserDto> GetUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException("User", userId);
        var roles = await userManager.GetRolesAsync(user);
        return ToDto(user, roles);
    }

    private async Task<AuthResponse> IssueTokensAsync(
        ApplicationUser user,
        CancellationToken cancellationToken,
        RefreshToken? rotated = null)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var roles = await userManager.GetRolesAsync(user);
        var (accessToken, accessExpiresAt) = tokenGenerator.CreateAccessToken(user, roles);

        var (refreshToken, refreshHash) = JwtTokenGenerator.CreateRefreshToken();
        var refreshEntity = RefreshToken.Issue(user.Id, refreshHash, now, TimeSpan.FromDays(jwtOptions.Value.RefreshTokenDays));
        db.RefreshTokens.Add(refreshEntity);
        rotated?.Revoke(now, refreshEntity.Id);

        await db.SaveChangesAsync(cancellationToken);

        return new AuthResponse(accessToken, accessExpiresAt, refreshToken, refreshEntity.ExpiresAt, ToDto(user, roles));
    }

    private async Task RevokeAllAsync(Guid userId, DateTime now, CancellationToken cancellationToken)
    {
        var active = await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ToListAsync(cancellationToken);
        active.ForEach(t => t.Revoke(now));
        await db.SaveChangesAsync(cancellationToken);
    }

    private static UserDto ToDto(ApplicationUser user, IEnumerable<string> roles) =>
        new(user.Id, user.Email!, user.FullName, roles.Order(StringComparer.Ordinal).ToList());

    private static void ThrowIfFailed(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new ValidationException(result.Errors.Select(e => new ValidationFailure(e.Code, e.Description)));
        }
    }
}
