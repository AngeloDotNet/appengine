namespace AppEngine.EFCore.Options;

/// <summary>
/// Configures how the current tenant is resolved.
/// </summary>
public sealed class TenantOptions
{
    /// <summary>
    /// Gets or sets the type of the claim that holds the tenant identifier.
    /// </summary>
    public string ClaimType { get; set; } = "tenant_id";
}
