using System.Text;
using AppEngine.Auth.JwtBearer;
using AppEngine.Auth.JwtBearer.Interfaces;
using AppEngine.Auth.JwtBearer.Settings;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace AppEngine.Auth;

/// <summary>
/// Provides extension methods to register the JWT bearer authentication from the configuration.
/// </summary>
public static class SimpleAuthenticationExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the authentication and the JWT bearer scheme configured in the given section.
        /// </summary>
        /// <param name="configuration">The application configuration.</param>
        /// <param name="sectionName">The name of the configuration section with the authentication settings.</param>
        /// <param name="addAuthorizationServices">Whether the authorization services are registered too.</param>
        /// <returns>The authentication builder, to allow chaining.</returns>
        public AuthenticationBuilder AddSimpleAuthentication(IConfiguration configuration, string sectionName, bool addAuthorizationServices = true)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);
            ArgumentException.ThrowIfNullOrWhiteSpace(sectionName);

            var defaultAuthenticationScheme = configuration.GetValue<string?>($"{sectionName}:DefaultScheme");

            if (string.IsNullOrWhiteSpace(defaultAuthenticationScheme))
            {
                defaultAuthenticationScheme = null; // treat empty/whitespace as no value.
            }

            var builder = services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = defaultAuthenticationScheme;
                options.DefaultChallengeScheme = defaultAuthenticationScheme;
            });

            return builder.AddSimpleAuthentication(configuration, sectionName, addAuthorizationServices);
        }
    }

    extension(AuthenticationBuilder builder)
    {
        /// <summary>
        /// Registers the JWT bearer scheme configured in the given section.
        /// </summary>
        /// <param name="configuration">The application configuration.</param>
        /// <param name="sectionName">The name of the configuration section with the authentication settings.</param>
        /// <param name="addAuthorizationServices">Whether the authorization services are registered too.</param>
        /// <returns>The authentication builder, to allow chaining.</returns>
        public AuthenticationBuilder AddSimpleAuthentication(IConfiguration configuration, string sectionName, bool addAuthorizationServices = true)
        {
            ArgumentNullException.ThrowIfNull(builder);
            ArgumentNullException.ThrowIfNull(configuration);
            ArgumentException.ThrowIfNullOrWhiteSpace(sectionName);

            if (addAuthorizationServices)
            {
                builder.Services.AddAuthorization();
            }

            CheckAddJwtBearer(builder, configuration.GetSection($"{sectionName}:JwtBearer"));

            return builder;
        }
    }

    private static void CheckAddJwtBearer(AuthenticationBuilder builder, IConfigurationSection section)
    {
        var settings = section.Get<JwtBearerSettings>();

        if (settings is null)
        {
            return;
        }

        // Un valore mancante o non valido impedisce la registrazione, prima ancora dell'avvio
        var validation = new JwtBearerSettingsValidator().Validate(null, settings);

        if (validation.Failed)
        {
            throw new OptionsValidationException(nameof(JwtBearerSettings), typeof(JwtBearerSettings), validation.Failures);
        }

        // Le stesse regole si ripetono all'avvio dell'host, per chi legge le opzioni da IOptions
        builder.Services.AddOptions<JwtBearerSettings>().Bind(section).ValidateOnStart();
        builder.Services.TryAddSingleton<IValidateOptions<JwtBearerSettings>, JwtBearerSettingsValidator>();

        builder.AddJwtBearer(settings.SchemeName, options =>
        {
            options.TokenValidationParameters = new()
            {
                AuthenticationType = settings.SchemeName,
                NameClaimType = settings.NameClaimType,
                RoleClaimType = settings.RoleClaimType,
                ValidateIssuer = settings.Issuers?.Length > 0,
                ValidIssuers = settings.Issuers,
                ValidateAudience = settings.Audiences?.Length > 0,
                ValidAudiences = settings.Audiences,
                ValidateIssuerSigningKey = true,
                // Accetta solo l'algoritmo configurato, come JwtBearerService: senza questo, ogni HMAC compatibile con la chiave passa.
                ValidAlgorithms = [settings.Algorithm],
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SecurityKey)),
                RequireExpirationTime = true,
                ValidateLifetime = true,
                ClockSkew = settings.ClockSkew
            };

            // I limiti sono applicati anche alle richieste HTTP, prima della verifica della firma, come in JwtBearerService.
            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    // Il middleware legge l'header solo dopo questo evento: il token va letto qui per poterlo controllare prima della firma.
                    var token = context.Token ?? ReadBearerToken(context.Request);

                    if (token is not null && !IsWithinTokenLimits(token, settings))
                    {
                        context.Fail("Token exceeds the configured limits");
                    }

                    return Task.CompletedTask;
                }
            };
        });

        builder.Services.TryAddSingleton<IJwtBearerService, JwtBearerService>();
    }

    // Legge il token dall'header Authorization con lo schema Bearer, senza validarlo.
    private static string? ReadBearerToken(HttpRequest request)
    {
        var authorization = request.Headers.Authorization.ToString();
        const string prefix = "Bearer ";

        return authorization.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? authorization[prefix.Length..] : null;
    }

    // Controlla dimensione e numero di claim di un token prima della firma; un token non leggibile non supera i limiti, e la validazione lo rifiuta dopo.
    private static bool IsWithinTokenLimits(string token, JwtBearerSettings settings)
    {
        if (Encoding.UTF8.GetByteCount(token) > settings.MaxTokenSizeBytes)
        {
            return false;
        }

        try
        {
            return new JsonWebTokenHandler().ReadJsonWebToken(token).Claims.Count() <= settings.MaxClaims;
        }
        catch (ArgumentException)
        {
            return true;
        }
    }
}