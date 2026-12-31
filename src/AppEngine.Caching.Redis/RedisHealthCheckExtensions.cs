namespace AppEngine.Caching.Redis;

/// <summary>
/// Extension methods to add Redis to the health checks.
/// </summary>
public static class RedisHealthCheckExtensions
{
    /// <summary>
    /// Adds a check that verifies the Redis server configured by <c>WithEngineRedis</c> answers.
    /// </summary>
    /// <param name="builder">The health checks builder, for example the one returned by <c>AddEngineHealthChecks</c>.</param>
    /// <param name="name">The name of the check.</param>
    /// <returns>The same builder.</returns>
    /// <remarks>
    /// <c>WithEngineRedis</c> is required: the check uses its connection settings, validated at startup. When Redis does not answer within
    /// <see cref="RedisConnectionOptions.HealthCheckTimeoutSeconds"/> the result is <see cref="HealthStatus.Degraded"/>, because
    /// the cache keeps working with its memory level.
    /// </remarks>
    /// <exception cref="ArgumentNullException">The builder is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The name is blank.</exception>
    public static IHealthChecksBuilder AddEngineRedisCheck(this IHealthChecksBuilder builder, string name = "redis")
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var services = builder.Services;

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<RedisConnectionOptions>, RedisConnectionOptionsValidator>());
        services.AddOptions<RedisConnectionOptions>().ValidateOnStart();
        services.TryAddSingleton<RedisHealthCheck>();

        builder.Add(new HealthCheckRegistration(
            name,
            provider => provider.GetRequiredService<RedisHealthCheck>(),
            HealthStatus.Degraded,
            tags: null));
        services.AddOptions<HealthCheckServiceOptions>()
            .PostConfigure<IOptions<RedisConnectionOptions>>((options, redis) =>
            {
                foreach (var registration in options.Registrations.Where(registration => registration.Name == name))
                {
                    registration.Timeout = TimeSpan.FromSeconds(redis.Value.HealthCheckTimeoutSeconds);
                }
            });

        return builder;
    }
}
