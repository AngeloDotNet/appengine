using Microsoft.OpenApi;

namespace AppEngine.Tools.OpenApi.Options;

/// <summary>
/// Options that describe the extra parameters added to every OpenAPI operation.
/// </summary>
public class OpenApiOperationOptions
{
    internal OpenApiOperationOptions()
    { }

    /// <summary>
    /// Gets the parameters added to every operation.
    /// </summary>
    public IList<OpenApiParameter> Parameters { get; } = [];
}