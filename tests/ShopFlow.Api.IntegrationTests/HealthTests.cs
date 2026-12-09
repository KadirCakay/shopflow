using System.Net;
using ShopFlow.Api.IntegrationTests.Infrastructure;

namespace ShopFlow.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public class HealthTests(ShopFlowApiFactory factory)
{
    [Fact]
    public async Task Health_WhenDatabaseIsReachable_Returns200()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/health", UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
