namespace AppEngine.Caching;

/// <summary>
/// Extension methods to register the engine cache.
/// </summary>
public static class CachingExtensions
{
    /// <summary>
    /// The configuration section read by the cache.
    /// </summary>
    public const string SectionName = "Caching";

    /// <summary>
    /// Adds the default FusionCache instance, configured from the <c>Caching</c> section.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <param name="configure">Optional code configuration, applied after the configuration section.</param>
    /// <returns>The FusionCache builder, to configure the cache further.</returns>
    /// <remarks>
    /// <see cref="FusionCacheOptions.CacheKeyPrefix"/> and the default entry duration are required, and are validated at startup.
    /// The sub-sections of the named caches are ignored.
    /// </remarks>
    /// <exception cref="ArgumentNullException">A required argument is <see langword="null"/>.</exception>
    public static IFusionCacheBuilder AddEngineCaching(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<FusionCacheOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var names = GetCacheNames(services);
        var section = configuration.GetSection(SectionName);

        return RegisterDefault(services, () => Without(section, names.Values), configure);
    }

    /// <summary>
    /// Adds the default FusionCache instance, configured from code only.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">The cache configuration.</param>
    /// <returns>The FusionCache builder, to configure the cache further.</returns>
    /// <remarks>
    /// <see cref="FusionCacheOptions.CacheKeyPrefix"/> and the default entry duration are required, and are validated at startup.
    /// </remarks>
    /// <exception cref="ArgumentNullException">A required argument is <see langword="null"/>.</exception>
    public static IFusionCacheBuilder AddEngineCaching(this IServiceCollection services, Action<FusionCacheOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        return RegisterDefault(services, () => null, configure);
    }

    /// <summary>
    /// Adds a named FusionCache instance, configured from the <c>Caching:&lt;cacheName&gt;</c> section.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="cacheName">The cache name, also used as the keyed service key.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <param name="configure">Optional code configuration, applied after the configuration section.</param>
    /// <returns>The FusionCache builder, to configure the cache further.</returns>
    /// <remarks>
    /// The cache is resolved with <see cref="IFusionCacheProvider"/> or as a keyed <see cref="IFusionCache"/>.
    /// It does not inherit the options of the default cache: prefix and default entry duration are required.
    /// </remarks>
    /// <exception cref="ArgumentNullException">A required argument is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The cache name is blank, contains <c>:</c> or is the name of an option.</exception>
    /// <exception cref="InvalidOperationException">A cache with the same name is already registered.</exception>
    public static IFusionCacheBuilder AddEngineCaching(
        this IServiceCollection services,
        string cacheName,
        IConfiguration configuration,
        Action<FusionCacheOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        return RegisterNamed(services, cacheName, configuration.GetSection(SectionName).GetSection(cacheName ?? string.Empty), configure);
    }

    /// <summary>
    /// Adds a named FusionCache instance, configured from code only.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="cacheName">The cache name, also used as the keyed service key.</param>
    /// <param name="configure">The cache configuration.</param>
    /// <returns>The FusionCache builder, to configure the cache further.</returns>
    /// <exception cref="ArgumentNullException">A required argument is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The cache name is blank, contains <c>:</c> or is the name of an option.</exception>
    /// <exception cref="InvalidOperationException">A cache with the same name is already registered.</exception>
    public static IFusionCacheBuilder AddEngineCaching(
        this IServiceCollection services,
        string cacheName,
        Action<FusionCacheOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        return RegisterNamed(services, cacheName, null, configure);
    }

    /// <summary>
    /// Accepts the settings of the distributed level for this cache.
    /// </summary>
    /// <param name="builder">The builder returned by <c>AddEngineCaching</c>.</param>
    /// <returns>The same builder.</returns>
    /// <remarks>
    /// For the packages that attach a distributed cache: it does not attach one.
    /// </remarks>
    /// <exception cref="ArgumentNullException">The builder is <see langword="null"/>.</exception>
    public static IFusionCacheBuilder AllowDistributedCacheSettings(this IFusionCacheBuilder builder)
        => Allow(builder, backplane: false);

    /// <summary>
    /// Accepts the settings of the backplane for this cache.
    /// </summary>
    /// <param name="builder">The builder returned by <c>AddEngineCaching</c>.</param>
    /// <returns>The same builder.</returns>
    /// <remarks>
    /// For the packages that attach a backplane: it does not attach one.
    /// </remarks>
    /// <exception cref="ArgumentNullException">The builder is <see langword="null"/>.</exception>
    public static IFusionCacheBuilder AllowBackplaneSettings(this IFusionCacheBuilder builder)
        => Allow(builder, backplane: true);

    private static IFusionCacheBuilder Allow(IFusionCacheBuilder builder, bool backplane)
    {
        ArgumentNullException.ThrowIfNull(builder);

        // The options of the default cache are the unnamed ones.
        var optionsName = builder.CacheName == FusionCacheOptions.DefaultCacheName ? Options.DefaultName : builder.CacheName;
        builder.Services.AddSingleton(new DistributedSupport(optionsName, backplane));

        return builder;
    }

    private static IFusionCacheBuilder RegisterDefault(
        IServiceCollection services,
        Func<IConfigurationSection?> section,
        Action<FusionCacheOptions>? configure)
    {
        AddValidatedOptions(services, Options.DefaultName, SectionName, section, configure);

        return services.AddFusionCache().WithRegisteredOptions();
    }

    private static IFusionCacheBuilder RegisterNamed(
        IServiceCollection services,
        string cacheName,
        IConfigurationSection? section,
        Action<FusionCacheOptions>? configure)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheName);

        // A name like that of an option would make its sub-section ambiguous with the default cache settings.
        if (cacheName.Contains(ConfigurationPath.KeyDelimiter, StringComparison.Ordinal)
            || typeof(FusionCacheOptions).GetProperties().Any(p => p.Name.Equals(cacheName, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ArgumentException($"'{cacheName}' is not a valid cache name.", nameof(cacheName));
        }

        if (!GetCacheNames(services).Values.Add(cacheName))
        {
            throw new InvalidOperationException($"The cache '{cacheName}' is already registered.");
        }

        AddValidatedOptions(services, cacheName, ConfigurationPath.Combine(SectionName, cacheName), () => section, configure);

        return services.AddFusionCache(cacheName).WithRegisteredOptions().AsKeyedServiceByCacheName();
    }

    private static void AddValidatedOptions(
        IServiceCollection services,
        string optionsName,
        string path,
        Func<IConfigurationSection?> section,
        Action<FusionCacheOptions>? configure)
    {
        services.AddSingleton<IValidateOptions<FusionCacheOptions>>(provider => new FusionCacheOptionsValidator(
            optionsName,
            path,
            section,
            [.. provider.GetServices<DistributedSupport>().Where(support => support.OptionsName == optionsName)]));
        services.AddOptions<FusionCacheOptions>(optionsName)
            .Configure(options =>
            {
                // FusionCache has its own default duration: reset it, so that a missing one is detected.
                options.DefaultEntryOptions.Duration = TimeSpan.Zero;
                section()?.Bind(options, binder => binder.ErrorOnUnknownConfiguration = true);
                configure?.Invoke(options);
            })
            .ValidateOnStart();
    }

    private static CacheNames GetCacheNames(IServiceCollection services)
    {
        var names = services.Select(d => d.IsKeyedService ? null : d.ImplementationInstance).OfType<CacheNames>().FirstOrDefault();

        if (names is null)
        {
            names = new CacheNames();
            services.AddSingleton(names);
        }

        return names;
    }

    // The section without the sub-sections of the named caches, keeping the full paths.
    private static IConfigurationSection Without(IConfigurationSection section, HashSet<string> names)
        => new ConfigurationBuilder()
            .AddInMemoryCollection(section.AsEnumerable()
                .Where(pair => pair.Key.Length <= section.Path.Length
                    || !names.Contains(pair.Key[(section.Path.Length + 1)..].Split(ConfigurationPath.KeyDelimiter)[0])))
            .Build()
            .GetSection(section.Path);
}
