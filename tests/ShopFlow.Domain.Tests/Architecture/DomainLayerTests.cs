using ShopFlow.Domain.Common;

namespace ShopFlow.Domain.Tests.Architecture;

public class DomainLayerTests
{
    [Fact]
    public void DomainAssembly_ReferencesOnlyTheBaseClassLibrary()
    {
        var references = typeof(Entity).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToList();

        references.ShouldAllBe(name => name.StartsWith("System") || name == "netstandard");
    }
}
