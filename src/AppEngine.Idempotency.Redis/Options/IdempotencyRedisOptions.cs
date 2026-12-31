namespace AppEngine.Idempotency.Redis.Options;

/// <summary>
/// The connection to the Redis server that holds the idempotency keys, read from the <c>Redis</c> section. The section is
/// the same one <c>TinyAppEngine.Caching.Redis</c> reads.
/// </summary>
public sealed record IdempotencyRedisOptions
{
    /// <summary>
    /// The configuration section read by the package.
    /// </summary>
    public const string SectionName = "Redis";

    /// <summary>
    /// The host name or address of the server.
    /// </summary>
    public string? Host { get; set; }

    /// <summary>
    /// The port of the server.
    /// </summary>
    public int Port { get; set; } = 6379;

    /// <summary>
    /// The password of the server. It comes from an environment variable or a secret store, never from a committed file.
    /// </summary>
    public string? Password { get; set; }

    /// <summary>
    /// Whether the connection is encrypted. Required when the traffic leaves the internal network.
    /// </summary>
    public bool UseTls { get; set; }

    /// <summary>
    /// Used by the health check of the cache package. It is accepted here so that the two packages can share the section.
    /// </summary>
    public int HealthCheckTimeoutSeconds { get; set; } = 5;

    /// <summary>
    /// Returns the server address, without the password.
    /// </summary>
    /// <returns>The host and the port.</returns>
    public override string ToString() => $"{Host}:{Port}";
}
