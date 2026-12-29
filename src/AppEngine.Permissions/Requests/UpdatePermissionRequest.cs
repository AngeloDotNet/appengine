namespace AppEngine.Permissions.Requests;

/// <summary>
/// The new data of a permission.
/// </summary>
/// <param name="Description">The new description, or <see langword="null"/> to remove it.</param>
public sealed record UpdatePermissionRequest(string? Description);
