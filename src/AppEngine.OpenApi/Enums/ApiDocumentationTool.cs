namespace AppEngine.OpenApi.Enums;

/// <summary>
/// Identifies the tool used to present the API documentation.
/// </summary>
public enum ApiDocumentationTool
{
    /// <summary>
    /// No documentation tool.
    /// </summary>
    None = 0,

    /// <summary>
    /// Swagger UI interface.
    /// </summary>
    SwaggerUI = 1,

    /// <summary>
    /// Scalar API reference interface.
    /// </summary>
    Scalar = 2
}