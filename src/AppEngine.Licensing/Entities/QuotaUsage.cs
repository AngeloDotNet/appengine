namespace AppEngine.Licensing.Entities;

/// <summary>
/// The units consumed of a quota in a period.
/// </summary>
public sealed class QuotaUsage
{
    /// <summary>Gets or sets the identifier of the license.</summary>
    public Guid LicenseId { get; set; }

    /// <summary>Gets or sets the code of the quota.</summary>
    public string Quota { get; set; } = "";

    /// <summary>Gets or sets the user; empty for the total of the license.</summary>
    public string UserId { get; set; } = "";

    /// <summary>Gets or sets the period: <c>yyyy-MM-dd</c>, <c>yyyy-MM</c>, or empty.</summary>
    public string Period { get; set; } = "";

    /// <summary>Gets or sets the units consumed.</summary>
    public long Used { get; set; }
}
