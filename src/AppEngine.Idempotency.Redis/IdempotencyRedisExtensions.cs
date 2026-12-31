namespace AppEngine.Idempotency.Redis;

/// <summary>
/// Extension methods to keep the idempotency keys in Redis.
/// </summary>
public static class IdempotencyRedisExtensions
{
    /// <summary>
    /// Replaces the in-memory store of <c>AddEngineIdempotency</c> with a store in Redis, configured from the <c>Redis</c> section.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <param name="configure">Optional code configuration, applied after the configuration section.</param>
    /// <returns>The same service collection.</returns>
    /// <remarks>
    /// <c>AddEngineIdempotency</c> is still required, before or after this call. <c>Idempotency:KeyPrefix</c> is required: every
    /// application that shares the server needs its own. The connection is validated at startup.
    /// </remarks>
    /// <exception cref="ArgumentNullException">A required argument is <see langword="null"/>.</exception>
    public static IServiceCollection AddEngineRedisIdempotencyStore(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<IdempotencyRedisOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var section = configuration.GetSection(IdempotencyRedisOptions.SectionName);

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<IdempotencyRedisOptions>, IdempotencyRedisOptionsValidator>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<IdempotencySettings>, KeyPrefixValidator>());
        services.AddOptions<IdempotencyRedisOptions>()
            .Configure(options =>
            {
                section.Bind(options, binder => binder.ErrorOnUnknownConfiguration = true);
                configure?.Invoke(options);
            })
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.Replace(ServiceDescriptor.Singleton<IIdempotencyStore, RedisIdempotencyStore>());

        return services;
    }
}
