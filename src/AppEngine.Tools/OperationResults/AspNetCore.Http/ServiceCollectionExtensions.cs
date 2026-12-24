using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AppEngine.Tools.OperationResults.AspNetCore.Http;

/// <summary>
/// Provides extension methods to register the operation result services.
/// </summary>
public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the <see cref="OperationResultOptions"/> used to convert operation results to HTTP responses.
        /// </summary>
        /// <param name="configuration">Optional action that configures the options.</param>
        /// <returns>The service collection, to allow chaining.</returns>
        public IServiceCollection AddOperationResult(Action<OperationResultOptions>? configuration = null)
        {
            var operationResultOptions = new OperationResultOptions();
            configuration?.Invoke(operationResultOptions);

            services.TryAddSingleton(operationResultOptions);

            return services;
        }
    }
}