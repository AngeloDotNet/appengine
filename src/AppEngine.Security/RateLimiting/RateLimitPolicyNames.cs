namespace AppEngine.Security.RateLimiting;

/// <summary>
/// Names of the rate limiting policies registered by the package.
/// </summary>
public static class RateLimitPolicyNames
{
    /// <summary>
    /// Stricter limit per client address, for login, password reset, registration and the endpoints that send messages.
    /// </summary>
    public const string Strict = "AppEngine.Strict";
}
