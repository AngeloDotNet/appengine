namespace AppEngine.Licensing.Responses;

/// <summary>
/// The units consumed of a quota.
/// </summary>
/// <param name="Quota">The code of the quota.</param>
/// <param name="UserId">The user, or <see langword="null"/> for the total of the license.</param>
/// <param name="Period">The period: <c>yyyy-MM-dd</c>, <c>yyyy-MM</c>, or empty.</param>
/// <param name="Used">The units consumed.</param>
public sealed record QuotaUsageResponse(string Quota, string? UserId, string Period, long Used);
