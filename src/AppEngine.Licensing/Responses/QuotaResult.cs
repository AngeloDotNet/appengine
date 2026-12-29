namespace AppEngine.Licensing.Responses;

/// <summary>
/// The outcome of a consumption.
/// </summary>
public enum QuotaStatus
{
    /// <summary>The units have been consumed.</summary>
    Granted,

    /// <summary>There are not enough units left: nothing has been consumed.</summary>
    Exceeded,

    /// <summary>No valid license of the user includes the quota.</summary>
    NotIncluded
}

/// <summary>
/// The result of a consumption.
/// </summary>
/// <param name="Status">The outcome.</param>
/// <param name="Receipt">What has been consumed, needed to give it back; only when granted.</param>
public sealed record QuotaResult(QuotaStatus Status, QuotaReceipt? Receipt = null);

/// <summary>
/// The units consumed by one operation.
/// </summary>
/// <param name="LicenseId">The license charged.</param>
/// <param name="Quota">The code of the quota.</param>
/// <param name="UserId">The user whose cap has been charged too, if any.</param>
/// <param name="Period">The period charged.</param>
/// <param name="Amount">The units consumed.</param>
public sealed record QuotaReceipt(Guid LicenseId, string Quota, string? UserId, string Period, long Amount);
