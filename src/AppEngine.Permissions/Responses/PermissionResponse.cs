namespace AppEngine.Permissions.Responses;

/// <summary>
/// A permission.
/// </summary>
/// <param name="Code">The code of the permission.</param>
/// <param name="Description">The optional description.</param>
public sealed record PermissionResponse(string Code, string? Description);
