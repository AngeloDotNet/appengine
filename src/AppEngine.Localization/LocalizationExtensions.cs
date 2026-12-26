using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.DependencyInjection;

namespace AppEngine.Localization;

/// <summary>
/// Provides extension methods to configure request localization.
/// </summary>
public static class LocalizationExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Configures request localization for the given cultures.
        /// </summary>
        /// <param name="cultures">The supported culture names; the first one is the default.</param>
        /// <returns>The service collection, to allow chaining.</returns>
        public IServiceCollection AddRequestLocalization(params string[] cultures) => services.AddRequestLocalization(cultures, null);

        /// <summary>
        /// Configures request localization for the given cultures and customizes the culture providers.
        /// </summary>
        /// <param name="cultures">The supported culture names; the first one is the default.</param>
        /// <param name="providersConfiguration">Optional action that configures the request culture providers.</param>
        /// <returns>The service collection, to allow chaining.</returns>
        public IServiceCollection AddRequestLocalization(IEnumerable<string> cultures, Action<IList<IRequestCultureProvider>>? providersConfiguration)
        {
            var supportedCultures = cultures.Select((string c) => new CultureInfo(c)).ToList();

            services.Configure(delegate (RequestLocalizationOptions options)
            {
                options.SupportedCultures = supportedCultures;
                options.SupportedUICultures = supportedCultures;
                options.DefaultRequestCulture = new RequestCulture(supportedCultures.First());
                providersConfiguration?.Invoke(options.RequestCultureProviders);
            });

            return services;
        }
    }
}