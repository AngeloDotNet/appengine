namespace AppEngine.CorrelationId.Options;

/// <summary>
/// Settings of the correlation ID, read from the <c>CorrelationId</c> section.
/// </summary>
public sealed class CorrelationIdSettings
{
    /// <summary>
    /// The configuration section read by the package.
    /// </summary>
    public const string SectionName = "CorrelationId";

    /// <summary>
    /// The request and response header that carries the correlation ID.
    /// </summary>
    public string HeaderName { get; set; } = "X-Correlation-Id";
}
