using System.ComponentModel.DataAnnotations;

namespace ShopFlow.Api.RateLimiting;

/// <summary>How many login attempts one IP address may make per window ("RateLimiting:Login" in appsettings).</summary>
internal sealed class LoginRateLimitOptions
{
    public const string SectionName = "RateLimiting:Login";

    [Range(1, int.MaxValue)]
    public int PermitLimit { get; set; } = 5;

    [Range(1, 3600)]
    public int WindowSeconds { get; set; } = 60;
}
