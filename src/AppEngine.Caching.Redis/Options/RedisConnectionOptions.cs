namespace AppEngine.Caching.Redis.Options;

/// <summary>
/// The connection to the Redis instance used as distributed cache and backplane.
/// </summary>
public sealed record RedisConnectionOptions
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
    /// The seconds after which the health check added by <c>AddEngineRedisCheck</c> gives up on the server.
    /// </summary>
    public int HealthCheckTimeoutSeconds { get; set; } = 5;

    /// <summary>
    /// Returns the server address, without the password.
    /// </summary>
    /// <returns>The host and the port.</returns>
    public override string ToString() => $"{Host}:{Port}";
}
