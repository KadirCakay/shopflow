namespace ShopFlow.Domain.Common;

/// <summary>
/// Base class for all entities. Ids are time-ordered GUIDs (v7), which keeps
/// B-tree indexes compact while still allowing ids to be created in memory.
/// </summary>
public abstract class Entity
{
    public Guid Id { get; protected set; } = Guid.CreateVersion7();
}
