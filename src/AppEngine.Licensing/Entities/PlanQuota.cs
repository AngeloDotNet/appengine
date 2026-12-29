namespace AppEngine.Licensing.Entities;

/// <summary>
/// A consumption quota included in a plan.
/// </summary>
public sealed class PlanQuota
{
    /// <summary>Gets or sets the code of the plan.</summary>
    public string PlanCode { get; set; } = "";

    /// <summary>Gets or sets the code of the quota.</summary>
    public string Quota { get; set; } = "";

    /// <summary>Gets or sets the units each license can consume in a period.</summary>
    public long Limit { get; set; }

    /// <summary>Gets or sets the units each user can consume of an organization license, if capped.</summary>
    public long? UserLimit { get; set; }

    /// <summary>Gets or sets how often the consumption starts again.</summary>
    public QuotaPeriod Period { get; set; }
}
