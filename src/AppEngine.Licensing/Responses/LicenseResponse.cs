namespace AppEngine.Licensing.Responses;

/// <summary>
/// A license.
/// </summary>
/// <param name="Id">The identifier.</param>
/// <param name="PlanCode">The code of the plan.</param>
/// <param name="TenantId">The organization, or <see langword="null"/> for a license of a user.</param>
/// <param name="UserId">The user, or <see langword="null"/> for a license of an organization.</param>
/// <param name="ValidFrom">When the license starts.</param>
/// <param name="ValidTo">When the license ends, if it does.</param>
/// <param name="Seats">The seats of an organization license.</param>
/// <param name="SeatsUsed">The seats assigned.</param>
public sealed record LicenseResponse(Guid Id, string PlanCode, string? TenantId, string? UserId, DateTimeOffset ValidFrom,
    DateTimeOffset? ValidTo, int Seats, int SeatsUsed);
