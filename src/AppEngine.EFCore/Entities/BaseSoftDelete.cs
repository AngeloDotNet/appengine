using AppEngine.EFCore.Entities.Interfaces;

namespace AppEngine.EFCore.Entities;

/// <summary>
/// Base class for auditable entities that are deleted logically instead of being removed.
/// </summary>
public abstract class BaseSoftDelete<TKey> : BaseAuditable<TKey>, ISoftDelete where TKey : IEquatable<TKey>
{
    /// <summary>
    /// Gets or sets a value indicating whether the entity is logically deleted.
    /// </summary>
    public bool IsDeleted { get; set; }
    /// <summary>
    /// Gets or sets the date and time of the logical deletion.
    /// </summary>
    public DateTime? DeletedAt { get; set; }
    /// <summary>
    /// Gets or sets the user who deleted the entity.
    /// </summary>
    public string? DeletedBy { get; set; }
}