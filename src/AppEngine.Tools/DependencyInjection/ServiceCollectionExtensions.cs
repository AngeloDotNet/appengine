using AppEngine.OpenApi.Settings;
using AppEngine.Tools.Extensions;
using AppEngine.Tools.Settings;
using AppEngine.Versioning.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenApiDi = AppEngine.OpenApi.DependencyInjection.ServiceCollectionExtensions;

namespace AppEngine.Tools.DependencyInjection;

/// <summary>
/// Provides extension methods to register the configuration helpers and the OpenAPI authentication of the Tools package.
/// </summary>
public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Configures services with a configuration section and returns a bound instance of the configuration object.
        /// </summary>
        /// <typeparam name="T">The type of the configuration object to bind.</typeparam>
        /// <param name="configuration">The configuration to read from.</param>
        /// <param name="sectionName">The name of the configuration section to bind.</param>
        /// <returns>A new instance of <typeparamref name="T"/> with values bound from the configuration section.</returns>
        public T? ConfigureAndGet<T>(IConfiguration configuration, string sectionName) where T : class
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);
            ArgumentNullException.ThrowIfNull(sectionName);

            var section = configuration.GetSection(sectionName);
            services.Configure<T>(section);

            var settings = Activator.CreateInstance<T>();
            section.Bind(settings);

            return settings;
        }

        /// <summary>
        /// Registers API versioning and the OpenAPI documents, describing the simple authentication and the Keycloak authentication when selected in the settings.
        /// </summary>
        /// <param name="apiVersions">The API versions to expose.</param>
        /// <param name="configuration">The application configuration.</param>
        /// <param name="apiOptionSettings">The settings that select the OpenAPI customizations.</param>
        /// <param name="apiPolicyOptions">The versioning policies to describe in the documents.</param>
        /// <param name="keyCloakSettings">The Keycloak settings used when the Keycloak authentication is enabled.</param>
        /// <returns>The service collection, to allow chaining.</returns>
        public IServiceCollection AddVersioningApi(string[] apiVersions, IConfiguration configuration, OpenApiOptionSettings apiOptionSettings,
            List<ApiPoliciesSettings> apiPolicyOptions, KeyCloakSettings keyCloakSettings)
        {
            ArgumentNullException.ThrowIfNull(configuration);
            ArgumentNullException.ThrowIfNull(apiOptionSettings);

            return OpenApiDi.AddVersioningApi(services, apiVersions, configuration, apiOptionSettings, apiPolicyOptions, options =>
            {
                if (apiOptionSettings.AddSimpleAuthentication)
                {
                    // Enable OpenAPI integration for simple authentication.
                    options.AddSimpleAuthentication(configuration, apiOptionSettings.SimpleAuthenticationSectionName);
                }

                if (apiOptionSettings.AddKeyCloakAuthentication)
                {
                    // Enable OpenAPI integration for Keycloak authentication.
                    options.AddKeyCloakAuthentication(keyCloakSettings);
                }
            });
        }
    }
}
