namespace AppEngine.Auth.Keycloak;

/// <summary>
/// Provides extension methods to protect an API with the access tokens of a Keycloak realm.
/// </summary>
public static class KeycloakAuthenticationExtensions
{
    // Solo firme asimmetriche: il realm pubblica chiavi pubbliche, che non devono poter valere come segreto HMAC
    private static readonly string[] Algorithms =
    [
        SecurityAlgorithms.RsaSha256, SecurityAlgorithms.RsaSha384, SecurityAlgorithms.RsaSha512,
        SecurityAlgorithms.RsaSsaPssSha256, SecurityAlgorithms.RsaSsaPssSha384, SecurityAlgorithms.RsaSsaPssSha512,
        SecurityAlgorithms.EcdsaSha256, SecurityAlgorithms.EcdsaSha384, SecurityAlgorithms.EcdsaSha512
    ];

    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the bearer authentication as default scheme, for the access tokens of the Keycloak realm
        /// configured in the given section, and the authorization services. Realm roles and roles of the client become
        /// roles of the user. ID tokens and refresh tokens are rejected.
        /// </summary>
        /// <param name="configuration">The application configuration.</param>
        /// <param name="sectionName">The name of the configuration section with the settings.</param>
        /// <returns>The authentication builder, to allow chaining.</returns>
        public AuthenticationBuilder AddKeycloakAuthentication(IConfiguration configuration, string sectionName = "Keycloak")
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);
            ArgumentException.ThrowIfNullOrWhiteSpace(sectionName);

            services.AddOptions<KeycloakSettings>().Bind(configuration.GetSection(sectionName)).ValidateOnStart();
            services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<KeycloakSettings>, KeycloakSettingsValidator>());
            services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
                .Configure<IOptions<KeycloakSettings>>((options, settings) => Configure(options, settings.Value));
            services.AddAuthorization();

            var builder = services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme);

            return builder.AddJwtBearer();
        }
    }

    private static void Configure(JwtBearerOptions options, KeycloakSettings settings)
    {
        var clientId = string.IsNullOrWhiteSpace(settings.ClientId) ? settings.Audience : settings.ClientId;

        options.Authority = settings.Authority;
        options.Audience = settings.Audience;
        options.RequireHttpsMetadata = settings.RequireHttpsMetadata;
        // I claim restano con i nomi del token: sub, preferred_username, realm_access
        options.MapInboundClaims = false;

        options.TokenValidationParameters.ValidateIssuer = true;
        options.TokenValidationParameters.ValidateAudience = true;
        options.TokenValidationParameters.ValidateLifetime = true;
        options.TokenValidationParameters.RequireExpirationTime = true;
        options.TokenValidationParameters.ValidateIssuerSigningKey = true;
        options.TokenValidationParameters.ValidAlgorithms = Algorithms;
        options.TokenValidationParameters.ClockSkew = settings.ClockSkew;
        options.TokenValidationParameters.NameClaimType = settings.NameClaimType;
        options.TokenValidationParameters.RoleClaimType = ClaimTypes.Role;

        // I controlli stanno nel gestore del token, non negli eventi: l'applicazione può sostituirli (es. per SignalR)
        options.TokenHandlers.Clear();
        options.TokenHandlers.Add(new KeycloakTokenHandler(clientId) { MapInboundClaims = false });
    }
}
