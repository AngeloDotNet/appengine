namespace AppEngine.Permissions.Responses;

/// <summary>
/// A permission granted to a role.
/// </summary>
/// <param name="PermissionCode">The code of the permission.</param>
/// <param name="TenantId">The tenant of the assignment, or <see langword="null"/> when it is valid in every tenant.</param>
public sealed record RolePermissionResponse(string PermissionCode, string? TenantId);
