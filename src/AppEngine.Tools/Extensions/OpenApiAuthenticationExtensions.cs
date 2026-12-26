using AppEngine.Tools.OpenApi.SimpleAuthentication;
using AppEngine.Tools.Settings;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Configuration;
using Microsoft.OpenApi;

namespace AppEngine.Tools.Extensions;

/// <summary>
/// Provides extension methods that describe the authentication schemes in the OpenAPI document.
/// </summary>
public static class OpenApiAuthenticationExtensions
{
    extension(OpenApiOptions options)
    {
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
