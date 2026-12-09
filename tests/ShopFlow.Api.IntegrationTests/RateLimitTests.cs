using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using ShopFlow.Api.IntegrationTests.Infrastructure;
using ShopFlow.Application.Auth;

namespace ShopFlow.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public class RateLimitTests(ShopFlowApiFactory factory)
{
    private const int PermitLimit = 3;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Login_AfterTooManyAttempts_Returns429WithRetryAfter()
    {
        // A separate host with a low limit (same database and Redis); the shared host allows many logins for other tests.
        await using var limited = factory.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["RateLimiting:Login:PermitLimit"] = PermitLimit.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    ["RateLimiting:Login:WindowSeconds"] = "60",
                })));
        var client = limited.CreateClient();
        var wrongLogin = new LoginRequest("nobody@test.local", "WrongPassw0rd");

        for (var i = 0; i < PermitLimit; i++)
        {
            (await client.PostAsJsonAsync("/api/auth/login", wrongLogin, Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        var blocked = await client.PostAsJsonAsync("/api/auth/login", wrongLogin, Ct);

        blocked.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        blocked.Headers.RetryAfter.ShouldNotBeNull();
        (await blocked.Content.ReadFromJsonAsync<ProblemDetails>(Ct))!.Status.ShouldBe(429);
    }

    [Fact]
    public async Task OtherEndpoints_AreNotLimitedByTheLoginPolicy()
    {
        await using var limited = factory.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(new Dictionary<string, string?> { ["RateLimiting:Login:PermitLimit"] = "1" })));
        var client = limited.CreateClient();

        for (var i = 0; i < 5; i++)
        {
            (await client.GetAsync("/api/categories", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        }
    }
}
