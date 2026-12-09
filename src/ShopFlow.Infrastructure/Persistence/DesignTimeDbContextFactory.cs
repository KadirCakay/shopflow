using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ShopFlow.Infrastructure.Persistence;

/// <summary>
/// Used only by the `dotnet ef` CLI to create migrations. Creating a migration does not
/// connect to the database, so no real credentials are needed here.
/// </summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>();
        DependencyInjection.ConfigureDbContext(options, "Host=localhost;Database=shopflow_design");
        return new AppDbContext(options.Options, TimeProvider.System);
    }
}
