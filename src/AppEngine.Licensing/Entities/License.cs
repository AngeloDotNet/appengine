namespace AppEngine.Licensing.Entities;

/// <summary>
/// A license of an organization, with seats to assign, or of a single user.
/// </summary>
public sealed class License
{
    /// <summary>Gets or sets the identifier.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the code of the plan.</summary>
    public string PlanCode { get; set; } = "";

    /// <summary>Gets or sets the organization that holds the license; empty for a license of a user.</summary>
    public string TenantId { get; set; } = "";

    /// <summary>Gets or sets the user that holds the license; empty for a license of an organization.</summary>
    public string UserId { get; set; } = "";

    /// <summary>Gets or sets the instant, in UTC, from which the license is valid.</summary>
    public DateTimeOffset ValidFrom { get; set; }

    /// <summary>Gets or sets the instant, in UTC, from which the license is no longer valid, if any.</summary>
    public DateTimeOffset? ValidTo { get; set; }

    /// <summary>Gets or sets the number of seats of an organization license.</summary>
    public int Seats { get; set; }

    /// <summary>Gets or sets the number of seats assigned.</summary>
    public int SeatsUsed { get; set; }
}
