namespace AppEngine.HealthChecks.Options;

/// <summary>
/// The settings of the health endpoints, read from the <c>HealthChecks</c> section.
/// </summary>
public sealed class HealthCheckSettings
{
    /// <summary>
    /// The configuration section read by the package.
    /// </summary>
    public const string SectionName = "HealthChecks";

    /// <summary>
    /// The path of the liveness endpoint.
    /// </summary>
    public string LivePath { get; set; } = "/health/live";

    /// <summary>
    /// The path of the readiness endpoint.
    /// </summary>
    public string ReadyPath { get; set; } = "/health/ready";

    /// <summary>
    /// Whether the endpoints skip authorization. With <see langword="false"/> they require an authenticated user.
    /// </summary>
    public bool AllowAnonymous { get; set; } = true;

    /// <summary>
    /// The seconds after which the database check fails.
    /// </summary>
    public int DatabaseTimeoutSeconds { get; set; } = 5;
}
