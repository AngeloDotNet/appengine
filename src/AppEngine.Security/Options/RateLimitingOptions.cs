namespace AppEngine.Security.Options;

/// <summary>
/// Configures the default rate limits. Counters are kept in memory, so each replica of the application counts on its own.
/// </summary>
public sealed class RateLimitingOptions
{
    /// <summary>Gets or sets the requests allowed in a window to each anonymous client address.</summary>
    public int AnonymousPermitLimit { get; set; } = 100;

    /// <summary>Gets or sets the requests allowed in a window to each authenticated user.</summary>
    public int AuthenticatedPermitLimit { get; set; } = 300;

    /// <summary>Gets or sets the length of the window of the global limit.</summary>
    public TimeSpan Window { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>Gets or sets the requests allowed in a window to each client address by the strict policy.</summary>
    public int StrictPermitLimit { get; set; } = 5;

    /// <summary>Gets or sets the length of the window of the strict policy.</summary>
    public TimeSpan StrictWindow { get; set; } = TimeSpan.FromMinutes(1);
}
