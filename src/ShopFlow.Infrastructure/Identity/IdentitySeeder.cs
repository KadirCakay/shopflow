using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ShopFlow.Application.Common.Security;
using ShopFlow.Infrastructure.Persistence.Seed;

namespace ShopFlow.Infrastructure.Identity;

internal sealed partial class IdentitySeeder(
    RoleManager<IdentityRole<Guid>> roleManager,
    UserManager<ApplicationUser> userManager,
    IOptions<SeedOptions> options,
    TimeProvider timeProvider,
    ILogger<IdentitySeeder> logger) : ISeeder
{
    public int Order => 0;

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole<Guid>(role));
            }
        }

        var seed = options.Value;
        await EnsureUserAsync(seed.AdminEmail, seed.AdminPassword, "Store Admin", [Roles.Admin, Roles.Customer]);
        await EnsureUserAsync(seed.CustomerEmail, seed.CustomerPassword, "Demo Customer", [Roles.Customer]);
    }

    private async Task EnsureUserAsync(string email, string? password, string fullName, string[] roles)
    {
        if (await userManager.FindByEmailAsync(email) is not null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            LogSkipped(logger, email);
            return;
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime,
        };
        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Could not seed user {email}: {string.Join("; ", result.Errors.Select(e => e.Description))}");
        }

        await userManager.AddToRolesAsync(user, roles);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Seed user {Email} skipped: no password configured")]
    private static partial void LogSkipped(ILogger logger, string email);
}
