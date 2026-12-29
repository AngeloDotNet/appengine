namespace AppEngine.Permissions.Requests;

/// <summary>
/// The permission to create.
/// </summary>
/// <param name="Code">The code of the permission.</param>
/// <param name="Description">The optional description.</param>
public sealed record CreatePermissionRequest(string? Code, string? Description);
