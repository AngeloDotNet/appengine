namespace AppEngine.Permissions.Requests;

/// <summary>
/// A permission to grant or deny to a user.
/// </summary>
/// <param name="UserId">The identifier of the user.</param>
/// <param name="PermissionCode">The code of the permission.</param>
/// <param name="TenantId">The tenant, or <see langword="null"/> for every tenant.</param>
/// <param name="IsGranted">Whether to grant or deny the permission; required.</param>
public sealed record UserPermissionRequest(string? UserId, string? PermissionCode, string? TenantId, bool? IsGranted);
