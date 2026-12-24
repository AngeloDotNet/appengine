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
}