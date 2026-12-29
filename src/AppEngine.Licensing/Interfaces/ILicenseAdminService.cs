namespace AppEngine.Licensing.Interfaces;

/// <summary>
/// Manages plans, licenses and seats. It does not check who calls it: the application must protect it.
/// </summary>
public interface ILicenseAdminService
{
    /// <summary>Creates a plan, or replaces its features and quotas.</summary>
    /// <param name="code">The code of the plan.</param>
    /// <param name="features">The features included.</param>
    /// <param name="quotas">The consumption quotas included.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The outcome.</returns>
    Task<Result> SavePlanAsync(string code, IReadOnlyCollection<string> features, IReadOnlyCollection<PlanQuotaRequest>? quotas = null,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes a plan that no license refers to.</summary>
    /// <param name="code">The code of the plan.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The outcome; a conflict when a license uses the plan.</returns>
    Task<Result> DeletePlanAsync(string code, CancellationToken cancellationToken = default);

    /// <summary>Creates the license of an organization.</summary>
    /// <param name="planCode">The code of the plan.</param>
    /// <param name="tenantId">The organization.</param>
    /// <param name="seats">The number of seats.</param>
    /// <param name="validFrom">When the license starts.</param>
    /// <param name="validTo">When the license ends, if it does.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The identifier of the license.</returns>
    Task<Result<Guid>> CreateOrganizationLicenseAsync(string planCode, string tenantId, int seats, DateTimeOffset validFrom,
        DateTimeOffset? validTo = null, CancellationToken cancellationToken = default);

    /// <summary>Creates the license of a single user.</summary>
    /// <param name="planCode">The code of the plan.</param>
    /// <param name="userId">The user.</param>
    /// <param name="validFrom">When the license starts.</param>
    /// <param name="validTo">When the license ends, if it does.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The identifier of the license.</returns>
    Task<Result<Guid>> CreateUserLicenseAsync(string planCode, string userId, DateTimeOffset validFrom, DateTimeOffset? validTo = null,
        CancellationToken cancellationToken = default);

    /// <summary>Changes the validity and, for an organization, the seats of a license.</summary>
    /// <param name="licenseId">The license.</param>
    /// <param name="validFrom">When the license starts.</param>
    /// <param name="validTo">When the license ends, if it does.</param>
    /// <param name="seats">The new number of seats, or <see langword="null"/> to keep it.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The outcome.</returns>
    Task<Result> UpdateLicenseAsync(Guid licenseId, DateTimeOffset validFrom, DateTimeOffset? validTo, int? seats = null,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes a license with its seats and consumption.</summary>
    /// <param name="licenseId">The license.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The outcome.</returns>
    Task<Result> DeleteLicenseAsync(Guid licenseId, CancellationToken cancellationToken = default);

    /// <summary>Assigns a seat of an organization license to a user.</summary>
    /// <param name="licenseId">The license.</param>
    /// <param name="userId">The user.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The outcome; a conflict when every seat is taken.</returns>
    Task<Result> AssignSeatAsync(Guid licenseId, string userId, CancellationToken cancellationToken = default);

    /// <summary>Frees the seat of a user.</summary>
    /// <param name="licenseId">The license.</param>
    /// <param name="userId">The user.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The outcome.</returns>
    Task<Result> RemoveSeatAsync(Guid licenseId, string userId, CancellationToken cancellationToken = default);

    /// <summary>Gets the licenses of an organization or of a user.</summary>
    /// <param name="tenantId">The organization, or <see langword="null"/> when asking for a user.</param>
    /// <param name="userId">The user, or <see langword="null"/> when asking for an organization.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The licenses; an error unless exactly one of the two is given.</returns>
    Task<Result<IReadOnlyList<LicenseResponse>>> GetLicensesAsync(string? tenantId = null, string? userId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the consumption of a license, in every period.</summary>
    /// <param name="licenseId">The license.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The consumption.</returns>
    Task<Result<IReadOnlyList<QuotaUsageResponse>>> GetUsageAsync(Guid licenseId, CancellationToken cancellationToken = default);
}
