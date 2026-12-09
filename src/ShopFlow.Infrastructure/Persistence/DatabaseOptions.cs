namespace ShopFlow.Infrastructure.Persistence;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    /// <summary>Apply pending EF Core migrations when the app starts (convenient for Docker and tests).</summary>
    public bool MigrateOnStartup { get; init; } = true;

    /// <summary>Insert demo categories, products and users when the database is empty.</summary>
    public bool SeedOnStartup { get; init; } = true;
}
