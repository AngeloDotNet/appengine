namespace AppEngine.Licensing.Options;

/// <summary>
/// The options of the licensing, bound from the <c>Licensing</c> section.
/// </summary>
public sealed class LicensingOptions
{
    /// <summary>Gets or sets the claim that identifies the user; <c>sub</c> falls back to the name identifier.</summary>
    public string UserIdClaimType { get; set; } = "sub";

    /// <summary>Gets or sets the claim that identifies the organization.</summary>
    public string TenantClaimType { get; set; } = "tenant_id";
}
