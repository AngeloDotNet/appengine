namespace AppEngine.Permissions.Interfaces;

/// <summary>
/// Computes the permissions of a user from the assignments to the roles and to the user.
/// </summary>
/// <remarks>
/// Roles come from the role claim of each authenticated identity; names, codes and identifiers are case-sensitive.
/// A permission is denied unless an assignment grants it, and a denial to the user wins over every grant.
/// Without a user identifier, or with an ambiguous or malformed user or tenant claim, every permission is denied.
/// </remarks>
public interface IPermissionService
{
    /// <summary>
    /// Returns the codes of the permissions of the user, in the tenant of the user.
    /// </summary>
    /// <param name="user">The authenticated principal.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The permission codes; empty when nothing is granted.</returns>
    Task<IReadOnlySet<string>> GetPermissionsAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks whether the user has a permission, in the tenant of the user.
    /// </summary>
    /// <param name="user">The authenticated principal.</param>
    /// <param name="permissionCode">The code of the permission.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><see langword="true"/> when the permission is granted.</returns>
    Task<bool> HasPermissionAsync(ClaimsPrincipal user, string permissionCode, CancellationToken cancellationToken = default);
}
