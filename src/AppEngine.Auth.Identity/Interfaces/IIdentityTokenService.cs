namespace AppEngine.Auth.Identity.Interfaces;

/// <summary>
/// Issues tokens to the users managed by ASP.NET Core Identity.
/// </summary>
public interface IIdentityTokenService
{
    /// <summary>
    /// Checks the credentials and creates the JWT of the user, with the identifier as <c>sub</c>, the roles and the
    /// claims of the user. A wrong password counts towards the lockout.
    /// </summary>
    /// <param name="userName">The user name.</param>
    /// <param name="password">The password.</param>
    /// <param name="cancellationToken">Token used to cancel the request before it starts.</param>
    /// <returns>
    /// The token, or <see langword="null"/> when the login is refused. The reason is not returned, so that the answer
    /// does not reveal whether the user exists.
    /// </returns>
    Task<string?> CreateTokenAsync(string userName, string password, CancellationToken cancellationToken = default);
}
