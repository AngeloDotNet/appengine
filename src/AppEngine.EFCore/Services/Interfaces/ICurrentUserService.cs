namespace AppEngine.EFCore.Services.Interfaces;

/// <summary>
/// Provides information about the user that is performing the current operation.
/// </summary>
public interface ICurrentUserService
{
    /// <summary>
    /// Gets the name of the current user, or <see langword="null"/> when there is none.
    /// </summary>
    string? UserName { get; }

    /// <summary>
    /// Gets the identifier of the current user read from the claims, or <see langword="null"/> when there is none.
    /// </summary>
    string? UserId { get; }

    /// <summary>
    /// Gets a value indicating whether the current user is authenticated.
    /// </summary>
    bool IsAuthenticated { get; }
}
