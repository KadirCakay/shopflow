namespace ShopFlow.Application.Common.Interfaces;

/// <summary>Creates human-readable order numbers such as SF-20261205-000123.</summary>
public interface IOrderNumberGenerator
{
    Task<string> NextAsync(DateTime utcNow, CancellationToken cancellationToken);
}
