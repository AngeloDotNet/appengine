using System.Security.Claims;

namespace AppEngine.Tools.SimpleAuthentication.JwtBearer.Interfaces;

/// <summary>
/// Creates, validates and refreshes JWT bearer tokens.
/// </summary>
public interface IJwtBearerService
{
    /// <summary>
    /// Creates a JWT bearer token.
    /// </summary>
    /// <param name="userName">The name of the user the token is issued to.</param>
    /// <param name="claims">Additional claims to include in the token.</param>
    /// <param name="issuer">The issuer; the first configured issuer is used when not specified.</param>
    /// <param name="audience">The audience; the first configured audience is used when not specified.</param>
    /// <param name="absoluteExpiration">The expiration of the token; the configured expiration time is used when not specified.</param>
    /// <returns>The serialized token.</returns>
    Task<string> CreateTokenAsync(string userName, IList<Claim>? claims = null, string? issuer = null, string? audience = null, DateTime? absoluteExpiration = null);
    /// <summary>
    /// Validates a JWT bearer token and throws when it is not valid.
    /// </summary>
    /// <param name="token">The token to validate.</param>
    /// <param name="validateLifetime">Whether the expiration of the token is checked.</param>
    /// <param name="cancellationToken">Token used to cancel the validation before it starts.</param>
    /// <returns>The principal that is described by the token.</returns>
    Task<ClaimsPrincipal> ValidateTokenAsync(string token, bool validateLifetime = true, CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates a JWT bearer token without throwing.
    /// </summary>
    /// <param name="token">The token to validate.</param>
    /// <param name="validateLifetime">Whether the expiration of the token is checked.</param>
    /// <returns>A result that tells whether the token is valid and holds the principal or the exception.</returns>
    async Task<JwtBearerValidationResult> TryValidateTokenAsync(string token, bool validateLifetime = true)
    {
        var result = new JwtBearerValidationResult();

        try
        {
            var principal = await ValidateTokenAsync(token, validateLifetime);
            result = new JwtBearerValidationResult { IsValid = true, Principal = principal };
        }
        catch (Exception ex)
        {
            result = new JwtBearerValidationResult { IsValid = false, Exception = ex };
        }

        return result;
    }

    /// <summary>
    /// Issues a new token with the claims of an existing one, checking its lifetime.
    /// </summary>
    /// <param name="token">The token to refresh.</param>
    /// <param name="absoluteExpiration">The expiration of the new token; the configured expiration time is used when not specified.</param>
    /// <param name="cancellationToken">Token used to cancel the refresh before it starts.</param>
    /// <returns>The new serialized token.</returns>
    Task<string> RefreshTokenAsync(string token, DateTime? absoluteExpiration = null, CancellationToken cancellationToken = default)
        => RefreshTokenAsync(token, true, absoluteExpiration, cancellationToken);

    /// <summary>
    /// Issues a new token with the claims of an existing one.
    /// </summary>
    /// <param name="token">The token to refresh.</param>
    /// <param name="validateLifetime">Whether the expiration of the existing token is checked.</param>
    /// <param name="absoluteExpiration">The expiration of the new token; the configured expiration time is used when not specified.</param>
    /// <param name="cancellationToken">Token used to cancel the refresh before it starts.</param>
    /// <returns>The new serialized token.</returns>
    Task<string> RefreshTokenAsync(string token, bool validateLifetime, DateTime? absoluteExpiration = null, CancellationToken cancellationToken = default);
}