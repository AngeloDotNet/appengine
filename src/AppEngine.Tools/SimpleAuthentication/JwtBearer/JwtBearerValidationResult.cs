using System.Diagnostics.CodeAnalysis;
using System.Security.Claims;

namespace AppEngine.Tools.SimpleAuthentication.JwtBearer;

/// <summary>
/// Represents the outcome of a token validation.
/// </summary>
public class JwtBearerValidationResult
{
    /// <summary>
    /// Gets or sets a value indicating whether the token is valid.
    /// </summary>
    [MemberNotNullWhen(true, nameof(Principal))]
    [MemberNotNullWhen(false, nameof(Exception))]
    public bool IsValid { get; set; }
    /// <summary>
    /// Gets or sets the principal described by the token, when it is valid.
    /// </summary>
    public ClaimsPrincipal? Principal { get; set; }
    /// <summary>
    /// Gets or sets the exception raised by the validation, when the token is not valid.
    /// </summary>
    public Exception? Exception { get; set; }
}