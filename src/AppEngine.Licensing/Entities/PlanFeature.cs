namespace AppEngine.Licensing.Entities;

/// <summary>
/// A feature included in a plan.
/// </summary>
public sealed class PlanFeature
{
    /// <summary>Gets or sets the code of the plan.</summary>
    public string PlanCode { get; set; } = "";

    /// <summary>Gets or sets the code of the feature.</summary>
    public string Feature { get; set; } = "";
}
