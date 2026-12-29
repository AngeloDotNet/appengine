namespace AppEngine.Permissions.Entities;

/// <summary>
/// Grants a permission to the users of a role.
/// </summary>
public sealed class RoleAssignment
{
    /// <summary>
    /// Gets or sets the name of the role, as written in the token.
    /// </summary>
    public required string RoleName { get; set; }

    /// <summary>
    /// Gets or sets the code of the granted permission.
    /// </summary>
    public required string PermissionCode { get; set; }

    /// <summary>
    /// Gets or sets the tenant in which the grant is valid; <see cref="PermissionTenant.Any"/> for every tenant.
    /// </summary>
    public string TenantId { get; set; } = PermissionTenant.Any;
}
