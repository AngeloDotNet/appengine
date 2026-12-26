using AppEngine.OpenApi.Filters;
using AppEngine.OpenApi.Options;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;

namespace AppEngine.OpenApi.Extensions;

/// <summary>
/// Provides extension methods to configure the OpenAPI document generation.
/// </summary>
public static class OpenApiExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the extra parameters that are added to every operation of the OpenAPI document.
        /// </summary>
        /// <param name="setupAction">The action that configures the parameters.</param>
        /// <returns>The service collection, to allow chaining.</returns>
        public IServiceCollection AddOpenApiOperationParameters(Action<OpenApiOperationOptions> setupAction)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(setupAction);

            var parameters = new OpenApiOperationOptions();
            setupAction.Invoke(parameters);

            services.AddTransient(_ => parameters);

            return services;
        }
    }

    extension(OpenApiOptions options)
    {
        /// <summary>
        /// Removes the list of servers from the OpenAPI document.
        /// </summary>
        /// <returns>The same options, to allow chaining.</returns>
        public OpenApiOptions RemoveServerList() => options.AddDocumentTransformer<RemoveServerListDocumentTransformer>();
        /// <summary>
        /// Adds the <c>Accept-Language</c> header to every operation, listing the supported cultures.
        /// </summary>
        /// <returns>The same options, to allow chaining.</returns>
        public OpenApiOptions AddAcceptLanguageHeader() => options.AddOperationTransformer<AcceptLanguageHeaderOperationTransformer>();
        /// <summary>
        /// Adds a default response, described by the problem details schema, to every operation.
        /// </summary>
        /// <returns>The same options, to allow chaining.</returns>
        public OpenApiOptions AddDefaultProblemDetailsResponse() => options.AddOperationTransformer<DefaultResponseOperationTransformer>();
        /// <summary>
        /// Adds the parameters registered with <c>AddOpenApiOperationParameters</c> to every operation.
        /// </summary>
        /// <returns>The same options, to allow chaining.</returns>
        public OpenApiOptions AddOperationParameters() => options.AddOperationTransformer<OpenApiParametersOperationFilter>();
        /// <summary>
        /// Describes as strings the properties whose <c>JsonNumberHandling</c> attribute writes numbers as strings.
        /// </summary>
        /// <returns>The same options, to allow chaining.</returns>
        public OpenApiOptions WriteNumberAsString() => options.AddSchemaTransformer<WriteNumberAsStringSchemaTransformer>();
        /// <summary>
        /// Describes all the query string parameters in camel case.
        /// </summary>
        /// <returns>The same options, to allow chaining.</returns>
        public OpenApiOptions DescribeAllParametersInCamelCase() => options.AddOperationTransformer<CamelCaseQueryParametersOperationTransformer>();
        /// <summary>
        /// Adds example values for <see cref="TimeSpan"/> and <see cref="TimeOnly"/> schemas.
        /// </summary>
        /// <returns>The same options, to allow chaining.</returns>
        public OpenApiOptions AddTimeExamples() => options.AddSchemaTransformer<TimeExampleSchemaTransformer>();
    }
}
