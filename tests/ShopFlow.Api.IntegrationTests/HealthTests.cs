using System.Net;
using System.Text.Json;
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

    [Fact]
    public async Task Health_ReportsDatabaseAndRedisChecks()
    {
        var client = factory.CreateClient();

        using var body = JsonDocument.Parse(await client.GetStringAsync(new Uri("/health", UriKind.Relative), TestContext.Current.CancellationToken));

        var checks = body.RootElement.GetProperty("checks");
        checks.GetProperty("database").GetProperty("status").GetString().ShouldBe("Healthy");
        checks.GetProperty("redis").GetProperty("status").GetString().ShouldBe("Healthy");
    }
}
