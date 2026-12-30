namespace AppEngine.Permissions.DependencyInjection;

/// <summary>
/// Extension methods to register the permissions.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// The configuration section of the options.
    /// </summary>
    public const string SectionName = "Permissions";

    /// <summary>
    /// The name of the cache of the assignments, configured from the <c>Caching:Permissions</c> section.
    /// </summary>
    public const string CacheName = "Permissions";

    /// <summary>
    /// Adds the permission service, the administration service, their cache and the authorization handler of the required permissions.
    /// </summary>
    /// <typeparam name="TDbContext">The context of the application, whose model contains the permission tables.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The builder of the cache, for example to add the distributed level.</returns>
    /// <remarks>
    /// The <c>Caching:Permissions</c> section requires the key prefix and the default entry duration, validated at startup.
    /// </remarks>
    /// <exception cref="ArgumentNullException">A required argument is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The permissions, or a cache with the same name, are already registered.</exception>
    public static IFusionCacheBuilder AddEnginePermissions<TDbContext>(this IServiceCollection services, IConfiguration configuration)
        where TDbContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var cache = services.AddEngineCaching(CacheName, configuration);

        services.AddOptions<PermissionOptions>()
            .Bind(configuration.GetSection(SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.UserIdClaimType), "Permissions:UserIdClaimType is required.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.TenantClaimType), "Permissions:TenantClaimType is required.")
            .ValidateOnStart();

        services.TryAddSingleton<IPermissionTenantReader, ClaimsPermissionTenantReader>();
        services.TryAddSingleton<IPermissionDatabaseKey, ConnectionPermissionDatabaseKey>();
        services.TryAddScoped<IPermissionService, PermissionService<TDbContext>>();

        services.TryAddSingleton(new PermissionContextRegistration<TDbContext>(services));
        services.TryAddScoped<IPermissionAdminService, PermissionAdminService<TDbContext>>();

        services.AddAuthorization();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IAuthorizationHandler, PermissionAuthorizationHandler>());
        // Senza SignalR nell'applicazione l'opzione resta inutilizzata
        services.Configure<HubOptions>(options => options.AddFilter<PermissionHubFilter>());

        return cache;
    }
}
