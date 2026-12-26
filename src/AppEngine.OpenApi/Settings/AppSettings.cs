using AppEngine.OpenApi.Enums;

namespace AppEngine.OpenApi.Settings;

/// <summary>
/// General application settings read from the configuration.
/// </summary>
public class AppSettings
{
    /// <summary>
    /// Gets the API versions exposed by the application.
    /// </summary>
    public string[] ApiVersions { get; init; } = [];
    /// <summary>
    /// Gets the names of the cultures supported by the application.
    /// </summary>
    public string[] SupportedCultures { get; init; } = [];
    /// <summary>
    /// Gets the tool used to present the API documentation.
    /// </summary>
    public ApiDocumentationTool ApiDocumentationTool { get; init; } = ApiDocumentationTool.SwaggerUI;
}