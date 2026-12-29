namespace AppEngine.Licensing.Interfaces;

/// <summary>
/// Reads what the licenses of a user allow.
/// </summary>
/// <remarks>
/// A user can use an organization license only with a seat assigned, and a license of their own without one.
/// </remarks>
public interface ILicenseService
{
    /// <summary>
    /// Gets the features of every license of the user valid now.
    /// </summary>
    /// <param name="user">The principal.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The codes of the features; none for an anonymous or unidentified user.</returns>
    Task<IReadOnlySet<string>> GetFeaturesAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tells whether the user can use a feature now.
    /// </summary>
    /// <param name="user">The principal.</param>
    /// <param name="feature">The code of the feature.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns><see langword="true"/> when a valid license of the user includes it.</returns>
    Task<bool> HasFeatureAsync(ClaimsPrincipal user, string feature, CancellationToken cancellationToken = default);
}
