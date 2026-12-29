namespace AppEngine.Permissions.Options;

/// <summary>
/// Names of the permission tables in the database of the application.
/// </summary>
public sealed class PermissionModelOptions
{
    /// <summary>
    /// Gets or sets the schema of the tables; the default schema of the context is used when <see langword="null"/>.
    /// </summary>
    public string? Schema { get; set; }

    /// <summary>
    /// Gets or sets the name of the table of the permissions.
    /// </summary>
    public string PermissionsTable { get; set; } = "Permissions";

    /// <summary>
    /// Gets or sets the name of the table of the assignments to the roles.
    /// </summary>
    public string RolePermissionsTable { get; set; } = "RolePermissions";

    /// <summary>
    /// Gets or sets the name of the table of the assignments to the users.
    /// </summary>
    public string UserPermissionsTable { get; set; } = "UserPermissions";
}
