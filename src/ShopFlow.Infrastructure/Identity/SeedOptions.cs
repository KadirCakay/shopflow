namespace ShopFlow.Infrastructure.Identity;

/// <summary>Demo accounts created on first start. Passwords come from configuration (.env / user secrets).</summary>
public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public string AdminEmail { get; init; } = "admin@shopflow.local";

    public string? AdminPassword { get; init; }

    public string CustomerEmail { get; init; } = "customer@shopflow.local";

    public string? CustomerPassword { get; init; }
}
