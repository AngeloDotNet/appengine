namespace AppEngine.Licensing.Entities;

/// <summary>
/// A plan that licenses refer to.
/// </summary>
public sealed class LicensePlan
{
    /// <summary>Gets or sets the code of the plan.</summary>
    public string Code { get; set; } = "";

    /// <summary>Gets or sets the features of the plan.</summary>
    public List<PlanFeature> Features { get; set; } = [];

    /// <summary>Gets or sets the consumption quotas of the plan.</summary>
    public List<PlanQuota> Quotas { get; set; } = [];
}
