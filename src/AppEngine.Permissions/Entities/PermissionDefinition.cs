namespace AppEngine.Permissions.Entities;

/// <summary>
/// A permission that can be assigned to roles and users.
/// </summary>
public sealed class PermissionDefinition
{
    /// <summary>
    /// Gets or sets the code that identifies the permission, for example <c>orders.delete</c>.
    /// </summary>
    public required string Code { get; set; }

    /// <summary>
    /// Gets or sets the optional description shown to who administers the permissions.
    /// </summary>
    public string? Description { get; set; }
}
