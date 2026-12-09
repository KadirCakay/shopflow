using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using ShopFlow.Api.IntegrationTests.Infrastructure;
using ShopFlow.Application.Auth;

namespace ShopFlow.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public class AuthTests(ShopFlowApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Register_WithValidData_Returns201AndTokensForCustomer()
    {
        var client = factory.CreateClient();
        var email = $"new-{Guid.NewGuid():N}@test.local";

        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, "Str0ngPass", "Ada Lovelace"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(Ct);
        auth!.AccessToken.ShouldNotBeNullOrWhiteSpace();
        auth.RefreshToken.ShouldNotBeNullOrWhiteSpace();
        auth.User.Email.ShouldBe(email);
        auth.User.Roles.ShouldBe(["Customer"]);
    }

    [Fact]
    public async Task Register_WithDuplicateEmail_Returns409()
    {
        var (_, existing) = await factory.CreateCustomerClientAsync(Ct);

        var response = await factory.CreateClient().PostAsJsonAsync(
            "/api/auth/register", new RegisterRequest(existing.User.Email, "Str0ngPass", "Someone"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Register_WithWeakPassword_Returns400WithPasswordError()
    {
        var response = await factory.CreateClient().PostAsJsonAsync(
            "/api/auth/register", new RegisterRequest("weak@test.local", "short", "Weak"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct);
        problem!.Errors.ShouldContainKey("password");
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401()
    {
        var (_, auth) = await factory.CreateCustomerClientAsync(Ct);

        var response = await factory.CreateClient().PostAsJsonAsync(
            "/api/auth/login", new LoginRequest(auth.User.Email, "WrongPassword1"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_AsSeededAdmin_ReturnsAdminRole()
    {
        var response = await factory.CreateClient().PostAsJsonAsync(
            "/api/auth/login", new LoginRequest(ShopFlowApiFactory.AdminEmail, ShopFlowApiFactory.AdminPassword), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(Ct);
        auth!.User.Roles.ShouldContain("Admin");
    }

    [Fact]
    public async Task Me_WithoutToken_Returns401()
    {
        var response = await factory.CreateClient().GetAsync(new Uri("/api/auth/me", UriKind.Relative), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_WithInvalidToken_Returns401()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-jwt");

        var response = await client.GetAsync(new Uri("/api/auth/me", UriKind.Relative), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_WithToken_ReturnsCurrentUser()
    {
        var (client, auth) = await factory.CreateCustomerClientAsync(Ct);

        var me = await client.GetFromJsonAsync<UserDto>("/api/auth/me", Ct);

        me!.Id.ShouldBe(auth.User.Id);
    }

    [Fact]
    public async Task Refresh_WithValidToken_RotatesTokens()
    {
        var (_, auth) = await factory.CreateCustomerClientAsync(Ct);
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(auth.RefreshToken), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var refreshed = await response.Content.ReadFromJsonAsync<AuthResponse>(Ct);
        refreshed!.RefreshToken.ShouldNotBe(auth.RefreshToken);
        refreshed.User.Id.ShouldBe(auth.User.Id);
    }

    [Fact]
    public async Task Refresh_ReusingRotatedToken_Returns401AndRevokesNewToken()
    {
        var (_, auth) = await factory.CreateCustomerClientAsync(Ct);
        var client = factory.CreateClient();
        var first = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(auth.RefreshToken), Ct);
        var rotated = await first.Content.ReadFromJsonAsync<AuthResponse>(Ct);

        var reuse = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(auth.RefreshToken), Ct);
        var afterReuse = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(rotated!.RefreshToken), Ct);

        reuse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        afterReuse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_WithUnknownToken_Returns401()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/refresh", new RefreshRequest("unknown"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
