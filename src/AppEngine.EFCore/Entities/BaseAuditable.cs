using AppEngine.EFCore.Entities.Interfaces;

namespace AppEngine.EFCore.Entities;

/// <summary>
/// Base class for entities that track who created and last modified them, and when.
/// </summary>
public abstract class BaseAuditable<TKey> : BaseEntity<TKey>, IAuditable where TKey : IEquatable<TKey>
{
    /// <summary>
    /// Gets or sets the creation date and time.
    /// </summary>
    public DateTime CreatedAt { get; set; }
    /// <summary>
    /// Gets or sets the user who created the entity.
    /// </summary>
    public string? CreatedBy { get; set; }

    /// <summary>
    /// Gets or sets the date and time of the last update.
    /// </summary>
    public DateTime? UpdatedAt { get; set; }
    /// <summary>
    /// Gets or sets the user who made the last update.
    /// </summary>
    public string? UpdatedBy { get; set; }
}