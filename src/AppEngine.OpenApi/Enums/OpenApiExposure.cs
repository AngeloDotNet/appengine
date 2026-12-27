namespace AppEngine.OpenApi.Enums;

/// <summary>
/// Defines in which environments the OpenAPI document and its interactive UI are exposed.
/// </summary>
public enum OpenApiExposure
{
    /// <summary>The document is not exposed: it is only generated at build time.</summary>
    None,

    /// <summary>The document is exposed only in the Development environment.</summary>
    Development,

    /// <summary>The document is exposed in every environment, behind the default authorization policy.</summary>
    Authenticated
}
