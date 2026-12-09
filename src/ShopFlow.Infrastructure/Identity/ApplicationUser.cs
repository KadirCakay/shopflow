using Microsoft.AspNetCore.Identity;

namespace ShopFlow.Infrastructure.Identity;

/// <summary>
/// The user account. It lives in Infrastructure (not Domain) because it inherits from ASP.NET Core
/// Identity; the domain only refers to users by their Guid id.
/// </summary>
public sealed class ApplicationUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
