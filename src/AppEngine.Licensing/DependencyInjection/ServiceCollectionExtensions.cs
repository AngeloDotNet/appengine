namespace AppEngine.Licensing.DependencyInjection;

/// <summary>
/// Extension methods to register the licensing.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// The configuration section of the options.
    /// </summary>
    public const string SectionName = "Licensing";

    /// <summary>
    /// Adds the license, quota and administration services and the authorization handler of the required features.
    /// </summary>
    /// <typeparam name="TDbContext">The context of the application, whose model contains the licensing tables.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddEngineLicensing<TDbContext>(this IServiceCollection services, IConfiguration configuration)
        where TDbContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<LicensingOptions>()
            .Bind(configuration.GetSection(SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.UserIdClaimType), "Licensing:UserIdClaimType is required.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.TenantClaimType), "Licensing:TenantClaimType is required.")
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<ILicenseTenantReader, ClaimsLicenseTenantReader>();
        services.TryAddScoped<LicenseResolver>();
        services.TryAddScoped<ILicenseService, LicenseService<TDbContext>>();
        services.TryAddScoped<IQuotaService, QuotaService<TDbContext>>();
        services.TryAddScoped<ILicenseAdminService, LicenseAdminService<TDbContext>>();

        services.AddAuthorization();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IAuthorizationHandler, FeatureAuthorizationHandler>());
        // Senza SignalR nell'applicazione l'opzione resta inutilizzata
        services.Configure<HubOptions>(options => options.AddFilter<FeatureHubFilter>());

        return services;
    }
}
