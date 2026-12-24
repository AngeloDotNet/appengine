namespace AppEngine.EFCore.Entities.Interfaces;

/// <summary>
/// Defines the audit properties filled automatically when an entity is saved.
/// </summary>
public interface IAuditable
{
    /// <summary>
    /// Gets or sets the creation date and time.
    /// </summary>
    DateTime CreatedAt { get; set; }
    /// <summary>
    /// Gets or sets the user who created the entity.
    /// </summary>
    string? CreatedBy { get; set; }

    /// <summary>
    /// Gets or sets the date and time of the last update.
    /// </summary>
    DateTime? UpdatedAt { get; set; }
    /// <summary>
    /// Gets or sets the user who made the last update.
    /// </summary>
    string? UpdatedBy { get; set; }
}