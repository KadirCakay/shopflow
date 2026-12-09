namespace ShopFlow.Domain.Common;

/// <summary>
/// Entities whose CreatedAt/UpdatedAt are stamped automatically when saved.
/// The persistence layer sets them from the injected clock, so domain methods stay free of time parameters.
/// </summary>
public interface IHasTimestamps
{
    DateTime CreatedAt { get; }

    DateTime UpdatedAt { get; }
}
