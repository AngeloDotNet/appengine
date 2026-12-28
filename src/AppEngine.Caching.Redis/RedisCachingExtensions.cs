namespace AppEngine.Caching.Redis;

/// <summary>
/// Extension methods to add Redis to the engine cache.
/// </summary>
public static class RedisCachingExtensions
{
    /// <summary>
    /// Adds Redis to the cache as distributed level (L2) and backplane, configured from the <c>Redis</c> section.
    /// </summary>
    /// <param name="builder">The builder returned by <c>AddEngineCaching</c>.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <param name="configure">Optional code configuration, applied after the configuration section.</param>
    /// <returns>The same builder.</returns>
    /// <remarks>
    /// Values are serialized with System.Text.Json. The backplane channel is the cache key prefix, unless
    /// <see cref="FusionCacheOptions.BackplaneChannelPrefix"/> is set. All the caches use the same Redis instance.
    /// </remarks>
    /// <exception cref="ArgumentNullException">A required argument is <see langword="null"/>.</exception>
    public static IFusionCacheBuilder WithEngineRedis(
        this IFusionCacheBuilder builder,
        IConfiguration configuration,
        Action<RedisConnectionOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(configuration);

        return Register(builder, configuration.GetSection(RedisConnectionOptions.SectionName), configure);
    }

    /// <summary>
    /// Adds Redis to the cache as distributed level (L2) and backplane, configured from code only.
    /// </summary>
    /// <param name="builder">The builder returned by <c>AddEngineCaching</c>.</param>
    /// <param name="configure">The connection configuration.</param>
    /// <returns>The same builder.</returns>
    /// <exception cref="ArgumentNullException">A required argument is <see langword="null"/>.</exception>
    public static IFusionCacheBuilder WithEngineRedis(this IFusionCacheBuilder builder, Action<RedisConnectionOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(configure);

        return Register(builder, null, configure);
    }

    // The factories are separate so that the tests can replace Redis with in-memory doubles.
    internal static IFusionCacheBuilder Attach(
        IFusionCacheBuilder builder,
        Func<IServiceProvider, IDistributedCache> distributedCache,
        Func<IServiceProvider, IFusionCacheBackplane> backplane)
    {
        // The options of the default cache are the unnamed ones.
        var optionsName = builder.CacheName == FusionCacheOptions.DefaultCacheName ? ConfigOptions.DefaultName : builder.CacheName;

        // Without a channel of its own, applications that share Redis would receive each other's notifications.
        builder.Services.AddOptions<FusionCacheOptions>(optionsName)
            .PostConfigure(options => options.BackplaneChannelPrefix ??= options.CacheKeyPrefix);

        return builder
            .AllowDistributedCacheSettings()
            .AllowBackplaneSettings()
            .WithSerializer(new FusionCacheSystemTextJsonSerializer())
            .WithDistributedCache(distributedCache)
            .WithBackplane(backplane);
    }

    private static IFusionCacheBuilder Register(
        IFusionCacheBuilder builder,
        IConfigurationSection? section,
        Action<RedisConnectionOptions>? configure)
    {
        var services = builder.Services;

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<RedisConnectionOptions>, RedisConnectionOptionsValidator>());
        services.AddOptions<RedisConnectionOptions>()
            .Configure(options =>
            {
                section?.Bind(options, binder => binder.ErrorOnUnknownConfiguration = true);
                configure?.Invoke(options);
            })
            .ValidateOnStart();

        // Keyed, so that the IDistributedCache of the application is not replaced.
        var key = $"AppEngine.Caching.Redis:{builder.CacheName}";
        services.TryAddKeyedSingleton<IDistributedCache>(key, (provider, _) =>
            new RedisCache(ConfigOptions.Create(new RedisCacheOptions { ConfigurationOptions = Connection(provider) })));

        return Attach(
            builder,
            provider => provider.GetRequiredKeyedService<IDistributedCache>(key),
            provider => new RedisBackplane(
                ConfigOptions.Create(new RedisBackplaneOptions { ConfigurationOptions = Connection(provider) }),
                provider.GetService<ILogger<RedisBackplane>>()));
    }

    // A new instance each time: a connection can change the object it receives.
    internal static ConfigurationOptions Connection(IServiceProvider provider)
    {
        var redis = provider.GetRequiredService<IOptions<RedisConnectionOptions>>().Value;
        var options = new ConfigurationOptions
        {
            Password = redis.Password,
            Ssl = redis.UseTls,
            // The application starts and works with the memory level even when Redis is down.
            AbortOnConnectFail = false,
        };
        options.EndPoints.Add(redis.Host!, redis.Port);

        return options;
    }
}
