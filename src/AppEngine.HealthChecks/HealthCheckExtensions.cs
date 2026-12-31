namespace AppEngine.HealthChecks;

/// <summary>
/// Extension methods for the liveness and readiness endpoints.
/// </summary>
public static class HealthCheckExtensions
{
    /// <summary>
    /// Registers the health checks and the settings of the endpoints, read from the <c>HealthChecks</c> section.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <param name="configure">Optional code configuration, applied after the configuration section.</param>
    /// <returns>The health checks builder: every check added to it takes part in the readiness endpoint.</returns>
    /// <remarks>The settings are validated at startup.</remarks>
    /// <exception cref="ArgumentNullException">A required argument is <see langword="null"/>.</exception>
    public static IHealthChecksBuilder AddEngineHealthChecks(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<HealthCheckSettings>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var section = configuration.GetSection(HealthCheckSettings.SectionName);

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<HealthCheckSettings>, HealthCheckSettingsValidator>());
        services.AddOptions<HealthCheckSettings>()
            .Configure(options =>
            {
                section.Bind(options, binder => binder.ErrorOnUnknownConfiguration = true);
                configure?.Invoke(options);
            })
            .ValidateOnStart();

        return services.AddHealthChecks();
    }

    /// <summary>
    /// Adds a check that verifies the database of an Entity Framework Core context can be reached.
    /// </summary>
    /// <typeparam name="TContext">The context, registered in the dependency injection.</typeparam>
    /// <param name="builder">The builder returned by <c>AddEngineHealthChecks</c>.</param>
    /// <param name="name">The name of the check, one for each context.</param>
    /// <returns>The same builder.</returns>
    /// <remarks>
    /// The check fails after <see cref="HealthCheckSettings.DatabaseTimeoutSeconds"/> and then the application is not ready.
    /// </remarks>
    /// <exception cref="ArgumentNullException">The builder is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The name is blank.</exception>
    public static IHealthChecksBuilder AddEngineDatabaseCheck<TContext>(this IHealthChecksBuilder builder, string name = "database")
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        builder.AddDbContextCheck<TContext>(name);
        builder.Services.AddOptions<HealthCheckServiceOptions>()
            .PostConfigure<IOptions<HealthCheckSettings>>((options, settings) =>
            {
                foreach (var registration in options.Registrations.Where(registration => registration.Name == name))
                {
                    registration.Timeout = TimeSpan.FromSeconds(settings.Value.DatabaseTimeoutSeconds);
                }
            });

        return builder;
    }

    /// <summary>
    /// Maps the liveness endpoint, which runs no check, and the readiness endpoint, which runs them all.
    /// </summary>
    /// <param name="endpoints">The endpoint route builder.</param>
    /// <returns>The group of the two endpoints, to add conventions such as <c>RequireHost</c>.</returns>
    /// <remarks>
    /// The response is only the status: <c>Healthy</c> or <c>Degraded</c> with <c>200</c>, <c>Unhealthy</c> with <c>503</c>.
    /// </remarks>
    /// <exception cref="ArgumentNullException">The builder is <see langword="null"/>.</exception>
    public static IEndpointConventionBuilder MapEngineHealthChecks(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var settings = endpoints.ServiceProvider.GetRequiredService<IOptions<HealthCheckSettings>>().Value;
        var group = endpoints.MapGroup(string.Empty);

        group.MapHealthChecks(settings.LivePath, new HealthCheckOptions { Predicate = _ => false });
        group.MapHealthChecks(settings.ReadyPath);

        if (settings.AllowAnonymous)
        {
            group.AllowAnonymous();
        }
        else
        {
            group.RequireAuthorization();
        }

        return group;
    }
}
