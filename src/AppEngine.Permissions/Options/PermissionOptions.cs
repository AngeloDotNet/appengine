namespace AppEngine.Permissions.Options;

/// <summary>
/// Options of the permission service, read from the <c>Permissions</c> section.
/// </summary>
public sealed record PermissionOptions
{
    /// <summary>
    /// Gets or sets the claim that identifies the user; the default is <c>sub</c>.
    /// </summary>
    /// <remarks>
    /// Only with the default value, <see cref="System.Security.Claims.ClaimTypes.NameIdentifier"/> is read when <c>sub</c> is missing:
    /// ASP.NET Core renames the claim unless <c>MapInboundClaims</c> is disabled.
    /// </remarks>
    public string UserIdClaimType { get; set; } = "sub";

    /// <summary>
    /// Gets or sets the claim that carries the tenant of the user; the default is <c>tenant_id</c>.
    /// </summary>
    public string TenantClaimType { get; set; } = "tenant_id";
}
