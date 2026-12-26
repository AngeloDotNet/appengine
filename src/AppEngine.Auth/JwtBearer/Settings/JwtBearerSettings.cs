using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace AppEngine.Auth.JwtBearer.Settings;

/// <summary>
/// Settings used to create and validate JWT bearer tokens.
/// </summary>
public class JwtBearerSettings
{
    /// <summary>
    /// Gets or sets the name of the authentication scheme.
    /// </summary>
    public string SchemeName { get; set; } = JwtBearerDefaults.AuthenticationScheme;
    /// <summary>
    /// Gets or sets the signing algorithm.
    /// </summary>
    public string Algorithm { get; set; } = SecurityAlgorithms.HmacSha256;
    /// <summary>
    /// Gets or sets the secret key used to sign the tokens; it must be provided.
    /// </summary>
    public string SecurityKey { get; set; } = null!;
    /// <summary>
    /// Gets or sets the valid issuers.
    /// </summary>
    public string[]? Issuers { get; set; }
    /// <summary>
    /// Gets or sets the valid audiences.
    /// </summary>
    public string[]? Audiences { get; set; }
    /// <summary>
    /// Gets or sets how long a newly created token is valid.
    /// </summary>
    public TimeSpan? ExpirationTime { get; set; }
    /// <summary>
    /// Gets or sets the tolerance applied when the expiration of a token is checked.
    /// </summary>
    public TimeSpan ClockSkew { get; set; } = TokenValidationParameters.DefaultClockSkew;
    /// <summary>
    /// Gets or sets the maximum size, in bytes, of a token accepted for validation.
    /// </summary>
    public int MaxTokenSizeBytes { get; set; } = 8192;
    /// <summary>
    /// Gets or sets the maximum number of claims accepted in a token.
    /// </summary>
    public int MaxClaims { get; set; } = 64;
    /// <summary>
    /// Gets or sets the claim type used for the name of the user.
    /// </summary>
    public string NameClaimType { get; set; } = ClaimsIdentity.DefaultNameClaimType;
    /// <summary>
    /// Gets or sets the claim type used for the roles of the user.
    /// </summary>
    public string RoleClaimType { get; set; } = ClaimsIdentity.DefaultRoleClaimType;
}