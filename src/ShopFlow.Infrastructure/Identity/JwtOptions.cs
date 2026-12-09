using System.ComponentModel.DataAnnotations;

namespace ShopFlow.Infrastructure.Identity;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; init; } = "shopflow-api";

    [Required]
    public string Audience { get; init; } = "shopflow-clients";

    /// <summary>HMAC-SHA256 key. Comes from user secrets / environment, never from source control.</summary>
    [Required]
    [MinLength(32, ErrorMessage = "Jwt:SigningKey must be at least 32 characters.")]
    public string SigningKey { get; init; } = string.Empty;

    [Range(1, 1440)]
    public int AccessTokenMinutes { get; init; } = 15;

    [Range(1, 90)]
    public int RefreshTokenDays { get; init; } = 7;
}
