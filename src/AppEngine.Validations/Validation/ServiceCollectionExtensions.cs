using Microsoft.Extensions.DependencyInjection;

namespace AppEngine.Validations.Validation;

/// <summary>
/// Provides extension methods to configure the validation behavior.
/// </summary>
public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Configures the <see cref="ValidationOptions"/> used by the validation endpoint filter.
        /// </summary>
        /// <param name="configureOptions">The action that configures the options.</param>
        /// <returns>The service collection, to allow chaining.</returns>
        public IServiceCollection ConfigureValidation(Action<ValidationOptions> configureOptions)
        {
            services.Configure(configureOptions);
            return services;
        }
    }
}