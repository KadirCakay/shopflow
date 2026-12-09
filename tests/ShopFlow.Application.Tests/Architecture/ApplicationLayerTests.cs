using ShopFlow.Application;

namespace ShopFlow.Application.Tests.Architecture;

public class ApplicationLayerTests
{
    [Theory]
    [InlineData("ShopFlow.Infrastructure")]
    [InlineData("ShopFlow.Api")]
    [InlineData("Npgsql")]
    [InlineData("Microsoft.AspNetCore")]
    public void ApplicationAssembly_DoesNotDependOnOuterLayers(string forbidden)
    {
        var references = typeof(DependencyInjection).Assembly.GetReferencedAssemblies().Select(a => a.Name!);

        references.ShouldNotContain(name => name.StartsWith(forbidden, StringComparison.Ordinal));
    }
}
