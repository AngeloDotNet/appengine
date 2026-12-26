using AppEngine.OpenApi.Enums;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace AppEngine.OpenApi.Settings;

/// <summary>
/// Reads the OpenAPI exposure from the <c>OpenApi:Exposure</c> configuration key and decides whether the document is exposed.
/// </summary>
public static class OpenApiExposureResolver
{
    /// <summary>
    /// The configuration key that holds the exposure.
    /// </summary>
    public const string ConfigurationKey = "OpenApi:Exposure";

    /// <summary>
    /// Reads the exposure from the configuration. A missing or empty value means <see cref="OpenApiExposure.Development"/>.
    /// </summary>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The configured exposure.</returns>
    /// <exception cref="InvalidOperationException">The value is not one of the known exposures, so the application does not start with an unclear setting.</exception>
    public static OpenApiExposure Resolve(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var value = configuration[ConfigurationKey];

        if (string.IsNullOrWhiteSpace(value))
        {
            return OpenApiExposure.Development;
        }

        // Confronto per nome senza distinzione di maiuscole: i valori numerici non sono accettati.
        foreach (var candidate in Enum.GetValues<OpenApiExposure>())
        {
            if (string.Equals(candidate.ToString(), value.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return candidate;
            }
        }

        throw new InvalidOperationException($"Invalid value for '{ConfigurationKey}': '{value}'. Allowed values are None, Development and Authenticated.");
    }

    /// <summary>
    /// Decides whether the OpenAPI document is exposed in the given environment.
    /// </summary>
    /// <param name="exposure">The configured exposure.</param>
    /// <param name="environment">The hosting environment.</param>
    /// <returns><see langword="true"/> when the document is exposed; otherwise <see langword="false"/>.</returns>
    public static bool IsDocumentExposed(OpenApiExposure exposure, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(environment);

        return exposure switch
        {
            OpenApiExposure.Development => environment.IsDevelopment(),
            OpenApiExposure.Authenticated => true,
            // None e qualunque valore non previsto: negare (fail closed).
            _ => false,
        };
    }
}
