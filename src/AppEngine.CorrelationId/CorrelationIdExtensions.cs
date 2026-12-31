namespace AppEngine.CorrelationId;

/// <summary>
/// Extension methods for the correlation ID of the requests.
/// </summary>
public static class CorrelationIdExtensions
{
    /// <summary>
    /// Registers the settings of the correlation ID, read from the <c>CorrelationId</c> section.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <param name="configure">Optional code configuration, applied after the configuration section.</param>
    /// <returns>The same service collection.</returns>
    /// <remarks>The settings are validated at startup.</remarks>
    /// <exception cref="ArgumentNullException">A required argument is <see langword="null"/>.</exception>
    public static IServiceCollection AddEngineCorrelationId(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<CorrelationIdSettings>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var section = configuration.GetSection(CorrelationIdSettings.SectionName);

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<CorrelationIdSettings>, CorrelationIdSettingsValidator>());
        services.AddOptions<CorrelationIdSettings>()
            .Configure(options =>
            {
                section.Bind(options, binder => binder.ErrorOnUnknownConfiguration = true);
                configure?.Invoke(options);
            })
            .ValidateOnStart();

        return services;
    }

    /// <summary>
    /// Gives every request a correlation ID, returns it in the response and adds it to the log scope.
    /// </summary>
    /// <param name="app">The application builder.</param>
    /// <returns>The same application builder.</returns>
    /// <remarks>
    /// Call it first, so that the logs of the following middleware carry the ID. The value sent by the client is kept when it is
    /// a single header of at most 128 ASCII letters, digits, <c>-</c>, <c>_</c> or <c>.</c>; otherwise a new one replaces it,
    /// also in the request headers, and the request goes on.
    /// </remarks>
    /// <exception cref="ArgumentNullException">The builder is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException"><c>AddEngineCorrelationId</c> has not been called.</exception>
    public static IApplicationBuilder UseEngineCorrelationId(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        // Le opzioni si risolvono anche senza registrazione: la sezione di configurazione sarebbe ignorata in silenzio
        if (!app.ApplicationServices.GetServices<IValidateOptions<CorrelationIdSettings>>().OfType<CorrelationIdSettingsValidator>().Any())
        {
            throw new InvalidOperationException($"Call {nameof(AddEngineCorrelationId)} on the service collection before {nameof(UseEngineCorrelationId)}.");
        }

        return app.UseMiddleware<CorrelationIdMiddleware>();
    }

    /// <summary>
    /// Returns the correlation ID of the request, for example to forward it to another service.
    /// </summary>
    /// <param name="context">The HTTP context.</param>
    /// <returns>The ID, or <see langword="null"/> when <c>UseEngineCorrelationId</c> has not run for the request.</returns>
    /// <exception cref="ArgumentNullException">The context is <see langword="null"/>.</exception>
    public static string? GetCorrelationId(this HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return context.Items[CorrelationIdMiddleware.ItemKey] as string;
    }
}
