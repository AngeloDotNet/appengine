using System.Text.Encodings.Web;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;

namespace AppEngine.Serialization;

/// <summary>
/// Provides extension methods to configure the HTTP JSON options.
/// </summary>
public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Configures HTTP JSON options to omit default values during serialization, convert enums to strings, and use
        /// UTC date time format.
        /// </summary>
        /// <returns>The service collection.</returns>
        public IServiceCollection AddHttpJsonOptions()
        {
            services.ConfigureHttpJsonOptions(options =>
            {
                options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault;

                options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
                options.SerializerOptions.Converters.Add(new UtcDateTimeConverter());

                options.SerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
            });

            return services;
        }
    }
}
