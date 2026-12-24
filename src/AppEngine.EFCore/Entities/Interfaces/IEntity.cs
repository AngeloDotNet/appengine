namespace AppEngine.EFCore.Entities.Interfaces;

/// <summary>
/// Defines an entity identified by a key.
/// </summary>
public interface IEntity<TKey> where TKey : IEquatable<TKey>
{
    /// <summary>
    /// Gets or sets the identifier of the entity.
    /// </summary>
    TKey Id { get; set; }
}