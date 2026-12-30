namespace AppEngine.Licensing.Requests;

/// <summary>
/// A consumption quota of a plan.
/// </summary>
/// <param name="Quota">The code of the quota.</param>
/// <param name="Limit">The units each license can consume in a period.</param>
/// <param name="Period">How often the consumption starts again.</param>
/// <param name="UserLimit">The units each user can consume of an organization license, if capped.</param>
public sealed record PlanQuotaRequest(string Quota, long Limit, QuotaPeriod Period, long? UserLimit = null);
