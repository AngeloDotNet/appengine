namespace AppEngine.OpenApi.DependencyInjection;

/// <summary>
/// Provides extension methods to configure the API documentation, versioning and OpenAPI services.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Configures and maps the specified API documentation tool to the application pipeline.
    /// </summary>
    /// <param name="appSettings">Application configuration settings.</param>
    /// <param name="toolDocumentation">The documentation tool to configure.</param>
    /// <param name="swaggerSettings">Configuration settings for Swagger UI.</param>
    /// <param name="scalarSettings">Configuration settings for Scalar.</param>
    /// <param name="app">The web application to configure.</param>
    /// <exception cref="InvalidOperationException">The exposure setting has an unknown value, or Swagger UI requires authentication without user name and password.</exception>
    public static void MapDocumentationTool(AppSettings appSettings, ApiDocumentationTool toolDocumentation, SwaggerSettings swaggerSettings,
        ScalarSettings scalarSettings, WebApplication app)
    {
        // La UI segue l'esposizione del documento: se il documento non è esposto, non si mostra nemmeno la UI.
        if (!OpenApiExposureResolver.IsDocumentExposed(OpenApiExposureResolver.Resolve(app.Configuration), app.Environment))
        {
            return;
        }

        switch (toolDocumentation)
        {
            case ApiDocumentationTool.SwaggerUI:
                // La protezione vale se è richiesta nell'argomento o nelle opzioni registrate con Configure<SwaggerSettings>.
                var registeredSettings = app.Services.GetRequiredService<IOptions<SwaggerSettings>>().Value;

                if (swaggerSettings.RequireAuthentication || registeredSettings.RequireAuthentication)
                {
                    // Il middleware deve controllare le credenziali ricevute qui; senza, restano quelle registrate.
                    var credentials = swaggerSettings.HasCredentials ? swaggerSettings : registeredSettings;

                    if (!credentials.HasCredentials)
                    {
                        throw new InvalidOperationException(SwaggerBasicAuthenticationMiddleware.MissingCredentialsMessage);
                    }

                    app.UseMiddleware<SwaggerBasicAuthenticationMiddleware>(Microsoft.Extensions.Options.Options.Create(credentials));
                }

                app.MapToolSwaggerUI(appSettings, swaggerSettings, true);
                break;

            case ApiDocumentationTool.Scalar:
                app.MapToolScalar(scalarSettings);
                break;
        }
    }

    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers API versioning, the OpenAPI documents of every API version and the OpenAPI customizations selected in the settings.
        /// </summary>
        /// <param name="apiVersions">The API versions to expose.</param>
        /// <param name="configuration">The application configuration.</param>
        /// <param name="apiOptionSettings">The settings that select the OpenAPI customizations.</param>
        /// <param name="apiPolicyOptions">The versioning policies to describe in the documents.</param>
        /// <param name="configureAuthentication">Optional action that adds the authentication schemes to the OpenAPI options of each document; it runs right after the server list is removed.</param>
        /// <returns>The service collection, to allow chaining.</returns>
        public IServiceCollection AddVersioningApi(string[] apiVersions, IConfiguration configuration, OpenApiOptionSettings apiOptionSettings,
            List<ApiPoliciesSettings> apiPolicyOptions, Action<OpenApiOptions>? configureAuthentication = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(apiVersions);
            ArgumentNullException.ThrowIfNull(configuration);
            ArgumentNullException.ThrowIfNull(apiOptionSettings);

            // Orologio usato dai transformer OpenAPI; un'app può registrarne uno proprio prima di questa chiamata.
            services.TryAddSingleton(TimeProvider.System);

            // Associa le impostazioni della documentazione alla sezione "ApiDocs" della configurazione.
            services.AddOptions<ApiDocsSettings>().Bind(configuration.GetSection("ApiDocs")).ValidateOnStart();

            services.AddApiVersioning(options => ApplyApiVersioningOptions(options, apiPolicyOptions))
                .AddApiExplorer(options =>
                {
                    options.GroupNameFormat = "'v'VVV";
                    options.SubstituteApiVersionInUrl = true;
                })
                // Rif: https://devblogs.microsoft.com/dotnet/api-versioning-in-dotnet-10-applications/?WT.mc_id=DT-MVP-5005050&utm_content=376554164&utm_medium=social&utm_source=linkedin&hss_channel=lcp-18055275#setting-up-api-versioning-with-openapi-for-minimal-apis
                .AddOpenApi();

            foreach (var description in apiVersions)
            {
                services.AddOpenApi(description, options =>
                {
                    if (apiOptionSettings.RemoveServerList)
                    {
                        // Remove Servers list in OpenAPI.
                        options.RemoveServerList();
                    }

                    // Authentication schemes are described by the caller (the AppEngine.Tools package), in the same position as before.
                    configureAuthentication?.Invoke(options);

                    if (apiOptionSettings.AddAcceptLanguageHeader)
                    {
                        // Add Accept-Language header to all endpoints.
                        options.AddAcceptLanguageHeader();
                    }

                    if (apiOptionSettings.AddDefaultProblemDetailsResponse)
                    {
                        // Add a default (error) response to all endpoints.
                        options.AddDefaultProblemDetailsResponse();
                    }

                    if (apiOptionSettings.AddOperationParameters)
                    {
                        // Enable OpenAPI integration for custom parameters.
                        options.AddOperationParameters();
                    }

                    if (apiOptionSettings.WriteNumberAsString)
                    {
                        // Respect the ignored JsonNumberHandling attribute.
                        options.WriteNumberAsString();
                    }

                    if (apiOptionSettings.DescribeAllParametersInCamelCase)
                    {
                        // Describe all query string parameters in Camel Case.
                        options.DescribeAllParametersInCamelCase();
                    }

                    if (apiOptionSettings.AddTimeExamples)
                    {
                        // Add time examples for TimeSpan and TimeOnly fields.
                        options.AddTimeExamples();
                    }

                    options.AddOperationTransformer<ApiVersionDeprecatedTransformer>();
                });

                // Registrato dopo la configurazione: il transformer del versionamento imposta il titolo, quindi deve girare prima di questo.
                services.PostConfigure<OpenApiOptions>(description, options => options.AddDocumentTransformer<DocumentInfoDocumentTransformer>());
            }

            return services;
        }

        /// <summary>
        /// Applies the URL segment version reader and the versioning policies to the Asp.Versioning options.
        /// </summary>
        /// <param name="options">The Asp.Versioning options to configure.</param>
        /// <param name="apiPolicyOptions">The versioning policies to apply; may be null.</param>
        internal static void ApplyApiVersioningOptions(ApiVersioningOptions options, List<ApiPoliciesSettings>? apiPolicyOptions)
        {
            options.ApiVersionReader = new UrlSegmentApiVersionReader();

            if (apiPolicyOptions is null)
            {
                return;
            }

            foreach (var policy in apiPolicyOptions)
            {
                var sunset = options.Policies.Sunset(policy.MajorVersion);

                // Data e link non configurati non si pubblicano: uscirebbero 01/01/0001 e un indirizzo inventato
                if (policy.EffectiveDate != default)
                {
                    sunset.Effective(policy.EffectiveDate);
                }

                if (!string.IsNullOrWhiteSpace(policy.Link))
                {
                    sunset.Link(policy.Link).Title(policy.Title).Type(policy.Type);
                }
            }
        }
    }

    extension(WebApplication app)
    {
        /// <summary>
        /// Maps the OpenAPI document of every API version when the <c>OpenApi:Exposure</c> setting exposes it.
        /// With <c>Authenticated</c> the document requires the default authorization policy.
        /// </summary>
        /// <returns>The web application, to allow chaining.</returns>
        /// <exception cref="InvalidOperationException">The exposure setting has an unknown value.</exception>
        public WebApplication MapOpenApiExposure()
        {
            var exposure = OpenApiExposureResolver.Resolve(app.Configuration);

            if (!OpenApiExposureResolver.IsDocumentExposed(exposure, app.Environment))
            {
                return app;
            }

            // Un documento per ogni versione dell'API, come registrato in AddVersioningApi.
            var documentEndpoint = app.MapOpenApi("/openapi/{documentName}.json").WithDocumentPerVersion();

            if (exposure == OpenApiExposure.Authenticated)
            {
                documentEndpoint.RequireAuthorization();
            }

            return app;
        }

        /// <summary>
        /// Configures Swagger UI with API version endpoints from the application settings.
        /// </summary>
        /// <param name="appSettings">The application settings containing API version information.</param>
        /// <param name="swaggerSettings">The Swagger UI settings, including the Keycloak options.</param>
        /// <param name="routePrefixSetEmpty">Indicates whether to serve Swagger UI at the application root.</param>
        /// <returns>The configured WebApplication instance.</returns>
        public WebApplication MapToolSwaggerUI(AppSettings appSettings, SwaggerSettings swaggerSettings, bool routePrefixSetEmpty = false)
        {
            ArgumentNullException.ThrowIfNull(appSettings);

            var routePrefix = routePrefixSetEmpty ? string.Empty : "swagger";

            app.MapSwaggerUI(routePrefix, options =>
            {
                var descriptions = app.DescribeApiVersions();

                foreach (var description in descriptions)
                {
                    options.SwaggerEndpoint($"/openapi/{description.GroupName}.json", $"{app.Environment.ApplicationName} {description.GroupName}");
                }

                if (swaggerSettings.UseKeyCloakAuth)
                {
                    options.OAuthClientId(swaggerSettings.KeyCloakClientId);
                    options.OAuthUsePkce();
                }
            });

            return app;
        }

        /// <summary>
        /// Maps the Scalar API reference UI to the web application with the specified settings.
        /// </summary>
        /// <param name="scalarSettings">The settings to configure the Scalar API reference UI.</param>
        /// <returns>The <see cref="WebApplication"/> instance for method chaining.</returns>
        public WebApplication MapToolScalar(ScalarSettings scalarSettings)
        {
            ArgumentNullException.ThrowIfNull(scalarSettings);

            app.MapScalarApiReference(options =>
            {
                var descriptions = app.DescribeApiVersions();
                var descriptionsCount = descriptions.Count;

                for (var i = 0; i < descriptionsCount; i++)
                {
                    var description = descriptions[i];

                    // In this example, we mark the first API version as the default. Adjust this logic as needed based on your versioning strategy.
                    var isDefault = false;

                    if (descriptionsCount > 1)
                    {
                        isDefault = i == 0;
                    }
                    else
                    {
                        isDefault = i == descriptions.Count - 1;
                    }

                    // isDefault is used to mark the default API version in Scalar.
                    // This decides which version is selected by default when users visit the Scalar UI.
                    options.AddDocument(description.GroupName, description.GroupName, isDefault: isDefault);
                }

                options.DarkMode = scalarSettings.DarkMode;
                options.ShowSidebar = scalarSettings.ShowSidebar;
                options.ShowDeveloperTools = scalarSettings.ShowDeveloperToolsVisibility;
                options.Theme = scalarSettings.Theme;
                options.Title = scalarSettings.Title;
                options.WithDefaultHttpClient(scalarSettings.Target, scalarSettings.Client);
            });

            return app;
        }
    }
}
