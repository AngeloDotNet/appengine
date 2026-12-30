namespace AppEngine.Licensing.Entities;

/// <summary>
/// A seat of an organization license assigned to a user.
/// </summary>
public sealed class LicenseSeat
{
    /// <summary>Gets or sets the identifier of the license.</summary>
    public Guid LicenseId { get; set; }

    /// <summary>Gets or sets the user that occupies the seat.</summary>
    public string UserId { get; set; } = "";
}
