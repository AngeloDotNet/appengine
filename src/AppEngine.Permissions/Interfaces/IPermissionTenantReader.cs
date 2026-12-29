namespace AppEngine.Permissions.Interfaces;

/// <summary>
/// Reads the tenant of a user; register another implementation to take it from somewhere else.
/// </summary>
public interface IPermissionTenantReader
{
    /// <summary>
    /// Reads the tenant of the user.
    /// </summary>
    /// <param name="user">The authenticated principal.</param>
    /// <param name="tenantId">The tenant, or <see langword="null"/> when the user has none.</param>
    /// <returns><see langword="false"/> when the tenant cannot be determined: every permission is then denied.</returns>
    bool TryGetTenant(ClaimsPrincipal user, out string? tenantId);
}
