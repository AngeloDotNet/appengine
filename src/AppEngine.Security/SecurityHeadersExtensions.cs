namespace AppEngine.Security;

/// <summary>
/// Provides extension methods to add the security headers to the responses.
/// </summary>
public static class SecurityHeadersExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Configures the security headers. Needed only to change the defaults: the values are validated at startup.
        /// </summary>
        /// <param name="configure">Optional action that changes the header values.</param>
        /// <returns>The service collection, to allow chaining.</returns>
        public IServiceCollection AddSecurityHeaders(Action<SecurityHeadersOptions>? configure = null)
        {
            var builder = services.AddOptions<SecurityHeadersOptions>()
                .Validate(HasValidValues, "Security header values must contain only printable ASCII characters.")
                .ValidateOnStart();

            if (configure is not null)
            {
                builder.Configure(configure);
            }

            return services;
        }
    }

    extension(IApplicationBuilder app)
    {
        /// <summary>
        /// Adds the security headers to every response that reaches this point of the pipeline. Call it early, before
        /// the middleware that can write a response.
        /// </summary>
        /// <returns>The application builder, to allow chaining.</returns>
        public IApplicationBuilder UseSecurityHeaders() => app.UseMiddleware<SecurityHeadersMiddleware>();
    }

    private static bool HasValidValues(SecurityHeadersOptions options)
        => new[]
        {
            options.ContentTypeOptions,
            options.FrameOptions,
            options.ReferrerPolicy,
            options.PermissionsPolicy,
            options.ContentSecurityPolicy,
            options.HtmlContentSecurityPolicy
        }.All(value => value?.Any(c => c is < ' ' or > '~') != true);
}
