using AppEngine.Tools.OpenApi;
using AppEngine.Tools.OpenApi.Filters;
using AppEngine.Tools.OpenApi.Options;
using AppEngine.Tools.OpenApi.SimpleAuthentication;
using AppEngine.Tools.Settings;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;

namespace AppEngine.Tools.Extensions;

/// <summary>
/// Provides extension methods to configure the OpenAPI document generation.
/// </summary>
public static class OpenApiExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the extra parameters that are added to every operation of the OpenAPI document.
        /// </summary>
        /// <param name="setupAction">The action that configures the parameters.</param>
        /// <returns>The service collection, to allow chaining.</returns>
        public IServiceCollection AddOpenApiOperationParameters(Action<OpenApiOperationOptions> setupAction)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(setupAction);

            var parameters = new OpenApiOperationOptions();
            setupAction.Invoke(parameters);

            services.AddTransient(_ => parameters);

            return services;
        }
    }

    extension(OpenApiOptions options)
    {
        /// <summary>
        /// Removes the list of servers from the OpenAPI document.
        /// </summary>
        /// <returns>The same options, to allow chaining.</returns>
        public OpenApiOptions RemoveServerList() => options.AddDocumentTransformer<RemoveServerListDocumentTransformer>();
        /// <summary>
        /// Adds the <c>Accept-Language</c> header to every operation, listing the supported cultures.
        /// </summary>
        /// <returns>The same options, to allow chaining.</returns>
        public OpenApiOptions AddAcceptLanguageHeader() => options.AddOperationTransformer<AcceptLanguageHeaderOperationTransformer>();
        /// <summary>
        /// Adds a default response, described by the problem details schema, to every operation.
        /// </summary>
        /// <returns>The same options, to allow chaining.</returns>
        public OpenApiOptions AddDefaultProblemDetailsResponse() => options.AddOperationTransformer<DefaultResponseOperationTransformer>();
        /// <summary>
        /// Adds the parameters registered with <c>AddOpenApiOperationParameters</c> to every operation.
        /// </summary>
        /// <returns>The same options, to allow chaining.</returns>
        public OpenApiOptions AddOperationParameters() => options.AddOperationTransformer<OpenApiParametersOperationFilter>();
        /// <summary>
        /// Describes as strings the properties whose <c>JsonNumberHandling</c> attribute writes numbers as strings.
        /// </summary>
        /// <returns>The same options, to allow chaining.</returns>
        public OpenApiOptions WriteNumberAsString() => options.AddSchemaTransformer<WriteNumberAsStringSchemaTransformer>();
        /// <summary>
        /// Describes all the query string parameters in camel case.
        /// </summary>
        /// <returns>The same options, to allow chaining.</returns>
        public OpenApiOptions DescribeAllParametersInCamelCase() => options.AddOperationTransformer<CamelCaseQueryParametersOperationTransformer>();
        /// <summary>
        /// Adds example values for <see cref="TimeSpan"/> and <see cref="TimeOnly"/> schemas.
        /// </summary>
        /// <returns>The same options, to allow chaining.</returns>
        public OpenApiOptions AddTimeExamples() => options.AddSchemaTransformer<TimeExampleSchemaTransformer>();

        /// <summary>
        /// Adds the security definitions of the simple authentication to the OpenAPI document.
        /// </summary>
        /// <param name="configuration">The application configuration.</param>
        /// <param name="sectionName">The name of the configuration section that holds the authentication settings.</param>
        public void AddSimpleAuthentication(IConfiguration configuration, string sectionName)
        {
            options.AddSimpleAuthentication(configuration, sectionName, [], []);
        }

        /// <summary>
        /// Adds the security definitions of the simple authentication to the OpenAPI document, with additional security requirements.
        /// </summary>
        /// <param name="configuration">The application configuration.</param>
        /// <param name="sectionName">The name of the configuration section that holds the authentication settings.</param>
        /// <param name="addSecurityRequirements">Additional security requirements to add to the document.</param>
        /// <param name="addSecurityDefinitionNames">Names of the additional security definitions to apply.</param>
        public void AddSimpleAuthentication(IConfiguration configuration, string sectionName,
            IEnumerable<OpenApiSecurityRequirement> addSecurityRequirements, IEnumerable<string> addSecurityDefinitionNames)
        {
            ArgumentNullException.ThrowIfNull(options);
            ArgumentNullException.ThrowIfNull(configuration);
            ArgumentException.ThrowIfNullOrWhiteSpace(sectionName);

            options.AddDocumentTransformer(new AuthenticationDocumentTransformer(configuration, sectionName, addSecurityRequirements, addSecurityDefinitionNames));
            options.AddDocumentTransformer<DefaultResponseDocumentTransformer>();
            options.AddOperationTransformer<AuthenticationOperationTransformer>();
        }

        /// <summary>
        /// Adds the Keycloak OAuth2 security definition to the OpenAPI document.
        /// </summary>
        /// <param name="settings">The Keycloak settings.</param>
        public void AddKeyCloakAuthentication(KeyCloakSettings settings)
        {
            ArgumentNullException.ThrowIfNull(options);
            ArgumentNullException.ThrowIfNull(settings);

            options.AddKeyCloakAuthentication(settings.Name, new()
            {
                AuthorizationUrl = new(settings.AuthorizationUrl),
                TokenUrl = new(settings.TokenUrl),
                Scopes = settings.Scopes
            });
        }

        internal void AddKeyCloakAuthentication(string name, OpenApiOAuthFlow authFlow)
        {
            ArgumentNullException.ThrowIfNull(options);
            ArgumentNullException.ThrowIfNull(authFlow);

            options.AddDocumentTransformer(new KeyCloakAuthenticationDocumentTransformer(name, authFlow));
        }
    }
}