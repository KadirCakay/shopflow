namespace ShopFlow.Infrastructure.Persistence.Seed;

/// <summary>Idempotent seed step: does nothing when its data already exists.</summary>
internal interface ISeeder
{
    int Order { get; }

    Task SeedAsync(CancellationToken cancellationToken);
}
