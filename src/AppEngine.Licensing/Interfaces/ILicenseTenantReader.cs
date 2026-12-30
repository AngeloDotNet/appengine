namespace AppEngine.Licensing.Interfaces;

/// <summary>
/// Reads the organization of a user; register another implementation to take it from somewhere else.
/// </summary>
public interface ILicenseTenantReader
{
    /// <summary>
    /// Reads the organization of the user.
    /// </summary>
    /// <param name="user">The authenticated principal.</param>
    /// <param name="tenantId">The organization, or <see langword="null"/> when the user has none.</param>
    /// <returns><see langword="false"/> when it cannot be determined: everything is then denied.</returns>
    bool TryGetTenant(ClaimsPrincipal user, out string? tenantId);
}
