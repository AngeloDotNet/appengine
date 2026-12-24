using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;

namespace AppEngine.Tools;

/// <summary>
/// Provides extension methods to register and customize the problem details responses.
/// </summary>
public static class ProblemDetailsExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the problem details services with the default customization.
        /// </summary>
        /// <returns>The service collection, to allow chaining.</returns>
        public IServiceCollection AddDefaultProblemDetails()
        {
            services.AddProblemDetails(options =>
            {
                options.CustomizeProblemDetails = context => context.UseDefaults();
            });

            return services;
        }
    }

    extension(ProblemDetailsContext context)
    {
        /// <summary>
        /// Fills the problem details with the default type, title, detail, instance, trace identifier and request identifier.
        /// </summary>
        public void UseDefaults()
        {
            var statusCode = context.ProblemDetails.Status.GetValueOrDefault(StatusCodes.Status500InternalServerError);

            context.ProblemDetails.Type ??= $"https://httpstatuses.io/{statusCode}";
            context.ProblemDetails.Title ??= ReasonPhrases.GetReasonPhrase(statusCode);
            context.ProblemDetails.Detail ??= context.Exception?.Message;
            context.ProblemDetails.Instance ??= $"{context.HttpContext.Request.Method} {context.HttpContext.Request.Path}";

            var activity = context.HttpContext.Features.Get<IHttpActivityFeature>()?.Activity;
            context.ProblemDetails.Extensions.TryAdd("traceId", activity?.Id);

            context.ProblemDetails.Extensions.TryAdd("requestId", context.HttpContext.TraceIdentifier);
        }
    }
}