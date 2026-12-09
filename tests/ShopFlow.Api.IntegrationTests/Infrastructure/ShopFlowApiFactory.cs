using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using ShopFlow.Application.Auth;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;
using Testcontainers.Redis;

namespace ShopFlow.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Boots the real API in memory against throw-away PostgreSQL, Redis and RabbitMQ containers.
/// The containers are shared by every test class in the collection; tests create their own
/// users and products so they do not depend on each other.
/// </summary>
public sealed class ShopFlowApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail = "admin@test.local";
    public const string AdminPassword = "Admin12345!";
    public const string TestPassword = "Passw0rd!";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private readonly RedisContainer _redis = new RedisBuilder("redis:8-alpine").Build();
    private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:4-management-alpine").Build();

    public async ValueTask InitializeAsync() =>
        await Task.WhenAll(_postgres.StartAsync(), _redis.StartAsync(), _rabbitMq.StartAsync());

    /// <summary>For tests that inspect the database directly.</summary>
    public string DatabaseConnectionString => _postgres.GetConnectionString();

    /// <summary>The broker the API publishes to, for tests that listen to integration events.</summary>
    public Uri RabbitMqUri => new(_rabbitMq.GetConnectionString());

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
        await _redis.DisposeAsync();
        await _rabbitMq.DisposeAsync();
    }

    /// <summary>Registers a brand-new customer and returns a client that sends its access token.</summary>
    public async Task<(HttpClient Client, AuthResponse Auth)> CreateCustomerClientAsync(CancellationToken cancellationToken = default)
    {
        var client = CreateClient();
        var email = $"user-{Guid.NewGuid():N}@test.local";
        var response = await client.PostAsJsonAsync(
            "/api/auth/register", new RegisterRequest(email, TestPassword, "Test User"), cancellationToken);
        response.EnsureSuccessStatusCode();
        var auth = (await response.Content.ReadFromJsonAsync<AuthResponse>(cancellationToken))!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return (client, auth);
    }

    public async Task<HttpClient> CreateAdminClientAsync(CancellationToken cancellationToken = default)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync(
            "/api/auth/login", new LoginRequest(AdminEmail, AdminPassword), cancellationToken);
        response.EnsureSuccessStatusCode();
        var auth = (await response.Content.ReadFromJsonAsync<AuthResponse>(cancellationToken))!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        // Connection strings are read while services are registered, before ConfigureAppConfiguration
        // sources are visible to Program.cs, so they are passed as host settings.
        builder.UseSetting("ConnectionStrings:Default", _postgres.GetConnectionString());
        builder.UseSetting("ConnectionStrings:Redis", _redis.GetConnectionString());
        builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Serilog:MinimumLevel:Default"] = "Warning",
                // Tests log in far more often than a person; RateLimitTests lowers this on its own host.
                ["RateLimiting:Login:PermitLimit"] = "10000",
                ["RabbitMq:Host"] = RabbitMqUri.Host,
                ["RabbitMq:Port"] = RabbitMqUri.Port.ToString(CultureInfo.InvariantCulture),
                ["RabbitMq:UserName"] = Uri.UnescapeDataString(RabbitMqUri.UserInfo.Split(':')[0]),
                ["RabbitMq:Password"] = Uri.UnescapeDataString(RabbitMqUri.UserInfo.Split(':')[1]),
                ["RabbitMq:OutboxPollInterval"] = "00:00:00.200",
                ["Jwt:SigningKey"] = "integration-tests-signing-key-0123456789abcdef",
                ["Seed:AdminEmail"] = AdminEmail,
                ["Seed:AdminPassword"] = AdminPassword,
                ["Seed:CustomerPassword"] = TestPassword,
            }));
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ShopFlowApiFactory>
{
    public const string Name = "api";
}
