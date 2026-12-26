namespace AppEngine.EFCore.Entities.Interfaces;

/// <summary>
/// Defines the properties that mark an entity as logically deleted.
/// </summary>
public interface ISoftDelete
{
    /// <summary>
    /// Gets or sets a value indicating whether the entity is logically deleted.
    /// </summary>
    bool IsDeleted { get; set; }
    /// <summary>
    /// Gets or sets the date and time of the logical deletion.
    /// </summary>
    DateTime? DeletedAt { get; set; }
    /// <summary>
    /// Gets or sets the user who deleted the entity.
    /// </summary>
    string? DeletedBy { get; set; }
}