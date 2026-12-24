using AppEngine.Tools.ExceptionHandlers;
using Microsoft.Extensions.DependencyInjection;

namespace AppEngine.Tools;

/// <summary>
/// Provides extension methods to register the default exception handler.
/// </summary>
public static class ExceptionHandlerExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers <c>DefaultExceptionHandler</c>, which turns unhandled exceptions into problem details responses.
        /// </summary>
        /// <returns>The service collection, to allow chaining.</returns>
        public IServiceCollection AddDefaultExceptionHandler()
        {
            services.AddProblemDetails();
            services.AddExceptionHandler<DefaultExceptionHandler>();

            return services;
        }
    }
}