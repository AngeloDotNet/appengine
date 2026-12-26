using System.Text;
using AppEngine.Auth.JwtBearer;
using AppEngine.Auth.JwtBearer.Interfaces;
using AppEngine.Auth.JwtBearer.Settings;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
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
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SecurityKey)),
                RequireExpirationTime = true,
                ValidateLifetime = true,
                ClockSkew = settings.ClockSkew
            };
        });

        builder.Services.TryAddSingleton<IJwtBearerService, JwtBearerService>();
    }
}