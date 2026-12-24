using Microsoft.AspNetCore.Routing;

namespace AppEngine.Routing;

/// <summary>
/// Marks a type that registers a group of endpoints.
/// </summary>
public interface IEndpointRouteHandlerBuilder
{
    /// <summary>
    /// Registers the endpoints on the given route builder.
    /// </summary>
    /// <param name="endpoints">The route builder to register the endpoints on.</param>
    static abstract void MapEndpoints(IEndpointRouteBuilder endpoints);
}