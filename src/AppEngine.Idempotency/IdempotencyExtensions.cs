namespace AppEngine.Idempotency;

/// <summary>
/// Extension methods for the idempotency of the requests.
/// </summary>
public static class IdempotencyExtensions
{
    /// <summary>
    /// Registers the idempotency services, with the settings read from the <c>Idempotency</c> section and the store in memory.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <param name="configure">Optional code configuration, applied after the configuration section.</param>
    /// <returns>The same service collection.</returns>
    /// <remarks>
    /// The settings are validated at startup. The store in memory serves one instance of the application: an
    /// <see cref="IIdempotencyStore"/> registered before this call replaces it.
    /// </remarks>
    /// <exception cref="ArgumentNullException">A required argument is <see langword="null"/>.</exception>
    public static IServiceCollection AddEngineIdempotency(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<IdempotencySettings>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var section = configuration.GetSection(IdempotencySettings.SectionName);

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<IdempotencySettings>, IdempotencySettingsValidator>());
        services.AddOptions<IdempotencySettings>()
            .Configure(options =>
            {
                section.Bind(options, binder => binder.ErrorOnUnknownConfiguration = true);
                configure?.Invoke(options);
            })
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IIdempotencyStore, MemoryIdempotencyStore>();
        services.TryAddSingleton<IdempotencyStartupCheck>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, IdempotencyStartupCheck>(
            provider => provider.GetRequiredService<IdempotencyStartupCheck>()));

        return services;
    }

    /// <summary>
    /// Deduplicates the requests of the marked endpoints that carry an <c>Idempotency-Key</c> header.
    /// </summary>
    /// <param name="app">The application builder.</param>
    /// <returns>The same application builder.</returns>
    /// <remarks>
    /// Call it after authentication and authorization, and before anything that reads the request body. Anonymous requests
    /// are not deduplicated. The application does not start when an endpoint is marked and this method is never called.
    /// </remarks>
    /// <exception cref="ArgumentNullException">The builder is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException"><c>AddEngineIdempotency</c> has not been called.</exception>
    public static IApplicationBuilder UseEngineIdempotency(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        // Le opzioni si risolvono anche senza registrazione: la sezione di configurazione sarebbe ignorata in silenzio
        if (!app.ApplicationServices.GetServices<IValidateOptions<IdempotencySettings>>().OfType<IdempotencySettingsValidator>().Any())
        {
            throw new InvalidOperationException($"Call {nameof(AddEngineIdempotency)} on the service collection before {nameof(UseEngineIdempotency)}.");
        }

        app.ApplicationServices.GetRequiredService<IdempotencyStartupCheck>().MiddlewareAdded = true;

        return app.UseMiddleware<IdempotencyMiddleware>();
    }

    /// <summary>
    /// Makes the requests of the endpoint, or of every endpoint of the group, idempotent.
    /// </summary>
    /// <typeparam name="TBuilder">The type of the endpoint builder.</typeparam>
    /// <param name="builder">The endpoint or the group.</param>
    /// <returns>The same builder.</returns>
    /// <remarks>
    /// The application does not start without <c>UseEngineIdempotency</c>. A request to the endpoint fails when the middleware
    /// runs before authentication, before <c>UseAuthorization</c> on an endpoint that requires authorization, or on a branch
    /// the request does not take.
    /// </remarks>
    /// <exception cref="ArgumentNullException">The builder is <see langword="null"/>.</exception>
    public static TBuilder WithEngineIdempotency<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Add(endpoint =>
        {
            endpoint.Metadata.Add(new EngineIdempotencyAttribute());
            endpoint.Metadata.Add(new IdempotencyConventionMarker());
        });
        builder.Finally(endpoint =>
        {
            if (endpoint.RequestDelegate is not { } next)
            {
                return;
            }

            endpoint.RequestDelegate = context =>
            {
                EnsureMiddlewareRan(context);
                return next(context);
            };
        });

        return builder;
    }

    // Senza il middleware, o con il middleware prima dell'autenticazione, l'operazione non sarebbe protetta dai doppioni
    internal static void EnsureMiddlewareRan(HttpContext context)
    {
        if (context.Items[IdempotencyMiddleware.SeenKey] is not bool sawUser
            || (!sawUser && context.User.Identity?.IsAuthenticated == true))
        {
            throw new InvalidOperationException(
                $"Call {nameof(UseEngineIdempotency)} after authentication: this endpoint asks for idempotency.");
        }
    }
}
