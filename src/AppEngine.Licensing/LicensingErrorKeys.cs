namespace AppEngine.Licensing;

/// <summary>
/// The translation keys of the errors.
/// </summary>
public static class LicensingErrorKeys
{
    /// <summary>A plan, feature or quota code is not valid.</summary>
    public const string Code = "ERROR_LICENSING_CODE";

    /// <summary>The user is not valid.</summary>
    public const string User = "ERROR_LICENSING_USER";

    /// <summary>The organization is not valid.</summary>
    public const string Tenant = "ERROR_LICENSING_TENANT";

    /// <summary>The validity ends before it starts.</summary>
    public const string Validity = "ERROR_LICENSING_VALIDITY";

    /// <summary>The number of seats is not valid, or lower than the seats assigned.</summary>
    public const string Seats = "ERROR_LICENSING_SEATS";

    /// <summary>A limit is negative, or a quota or feature is repeated.</summary>
    public const string Limit = "ERROR_LICENSING_LIMIT";

    /// <summary>No valid license of the user includes the feature required by a hub method.</summary>
    public const string FeatureNotIncluded = "ERROR_FEATURE_NOT_INCLUDED";

    /// <summary>The quota is used up.</summary>
    public const string QuotaExceeded = "ERROR_QUOTA_EXCEEDED";

    /// <summary>No valid license of the user includes the quota.</summary>
    public const string QuotaNotIncluded = "ERROR_QUOTA_NOT_INCLUDED";
}
