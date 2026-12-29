namespace AppEngine.Permissions.Entities;

/// <summary>
/// Grants or denies a permission to a single user. A denial wins over every grant.
/// </summary>
public sealed class UserAssignment
{
    /// <summary>
    /// Gets or sets the identifier of the user, as written in the token.
    /// </summary>
    public required string UserId { get; set; }

    /// <summary>
    /// Gets or sets the code of the permission.
    /// </summary>
    public required string PermissionCode { get; set; }

    /// <summary>
    /// Gets or sets the tenant in which the assignment is valid; <see cref="PermissionTenant.Any"/> for every tenant.
    /// </summary>
    public string TenantId { get; set; } = PermissionTenant.Any;

    /// <summary>
    /// Gets or sets whether the permission is granted; <see langword="false"/> denies it.
    /// </summary>
    public required bool IsGranted { get; set; }
}
