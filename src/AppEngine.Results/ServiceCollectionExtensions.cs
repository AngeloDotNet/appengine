using Microsoft.Extensions.DependencyInjection;
using OperationResults.AspNetCore.Http;

namespace AppEngine.Results;

/// <summary>
/// Provides extension methods to register the mapping of operation results.
/// </summary>
public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the mapping of operation results to HTTP responses.
        /// </summary>
        /// <param name="configuration">Optional action that customizes the status codes and the validation errors format.</param>
        /// <returns>The service collection, to allow chaining.</returns>
        public IServiceCollection AddApiResults(Action<OperationResultOptions>? configuration = null)
            => services.AddOperationResult(configuration);
    }
}
