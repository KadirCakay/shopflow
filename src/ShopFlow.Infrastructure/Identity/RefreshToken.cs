namespace ShopFlow.Infrastructure.Identity;

/// <summary>
/// A long-lived token used to obtain new access tokens. Only a SHA-256 hash is stored, so a
/// database leak does not reveal usable tokens. Tokens are rotated on every use.
/// </summary>
public sealed class RefreshToken
{
    public Guid Id { get; private set; } = Guid.CreateVersion7();

    public Guid UserId { get; private set; }

    public string TokenHash { get; private set; } = null!;

    public DateTime CreatedAt { get; private set; }

    public DateTime ExpiresAt { get; private set; }

    public DateTime? RevokedAt { get; private set; }

    public Guid? ReplacedByTokenId { get; private set; }

    /// <summary>xmin concurrency token: two parallel refreshes with the same token cannot both rotate it.</summary>
    public uint Version { get; private set; }

    public static RefreshToken Issue(Guid userId, string tokenHash, DateTime utcNow, TimeSpan lifetime) => new()
    {
        UserId = userId,
        TokenHash = tokenHash,
        CreatedAt = utcNow,
        ExpiresAt = utcNow.Add(lifetime),
    };

    public bool IsActive(DateTime utcNow) => RevokedAt is null && ExpiresAt > utcNow;

    public void Revoke(DateTime utcNow, Guid? replacedByTokenId = null)
    {
        RevokedAt ??= utcNow;
        ReplacedByTokenId = replacedByTokenId;
    }
}
