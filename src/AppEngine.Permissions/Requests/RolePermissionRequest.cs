namespace AppEngine.Permissions.Requests;

/// <summary>
/// A permission to grant to a role.
/// </summary>
/// <param name="RoleName">The name of the role.</param>
/// <param name="PermissionCode">The code of the permission.</param>
/// <param name="TenantId">The tenant, or <see langword="null"/> for every tenant.</param>
public sealed record RolePermissionRequest(string? RoleName, string? PermissionCode, string? TenantId);
