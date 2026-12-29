namespace AppEngine.Security;

/// <summary>
/// Provides extension methods to register the default rate limits.
/// </summary>
public static class RateLimitingExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers a global limit per authenticated user, or per client address for anonymous requests, and the
        /// <see cref="RateLimitPolicyNames.Strict"/> policy. A rejected request gets <c>429</c> with <c>Retry-After</c>
        /// and problem details. The application still has to call <c>UseRateLimiter</c>, after authentication.
        /// </summary>
        /// <param name="configure">Optional action that changes the limits.</param>
        /// <returns>The service collection, to allow chaining.</returns>
        public IServiceCollection AddDefaultRateLimiting(Action<RateLimitingOptions>? configure = null)
        {
            var builder = services.AddOptions<RateLimitingOptions>()
                .Validate(options => options.AnonymousPermitLimit > 0 && options.AuthenticatedPermitLimit > 0
                    && options.StrictPermitLimit > 0, "Rate limiting permit limits must be greater than zero.")
                .Validate(options => options.Window > TimeSpan.Zero && options.StrictWindow > TimeSpan.Zero,
                    "Rate limiting windows must be greater than zero.")
                .ValidateOnStart();

            if (configure is not null)
            {
                builder.Configure(configure);
            }

            services.AddRateLimiter(_ => { });
            // Una sola registrazione anche se il metodo è chiamato due volte: la politica non si può ridefinire
            services.TryAddEnumerable(ServiceDescriptor.Singleton<IConfigureOptions<RateLimiterOptions>, ConfigureRateLimiter>());

            return services;
        }
    }
}
