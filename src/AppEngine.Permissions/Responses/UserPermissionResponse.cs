namespace AppEngine.Permissions.Responses;

/// <summary>
/// A permission granted or denied to a user.
/// </summary>
/// <param name="PermissionCode">The code of the permission.</param>
/// <param name="TenantId">The tenant of the assignment, or <see langword="null"/> when it is valid in every tenant.</param>
/// <param name="IsGranted">Whether the permission is granted; <see langword="false"/> denies it.</param>
public sealed record UserPermissionResponse(string PermissionCode, string? TenantId, bool IsGranted);
