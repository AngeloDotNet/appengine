using AppEngine.EFCore.Entities.Interfaces;

namespace AppEngine.EFCore.Entities;

/// <summary>
/// Base class for entities identified by a key.
/// </summary>
public abstract class BaseEntity<TKey> : IEntity<TKey> where TKey : IEquatable<TKey>
{
    /// <summary>
    /// Gets or sets the identifier of the entity.
    /// </summary>
    public TKey Id { get; set; } = default!;
}