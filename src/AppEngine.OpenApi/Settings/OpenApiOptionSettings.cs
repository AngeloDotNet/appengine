namespace AppEngine.OpenApi.Settings;

/// <summary>
/// Settings that select which OpenAPI customizations are enabled.
/// </summary>
public class OpenApiOptionSettings
{
    /// <summary>
    /// Gets or sets a value indicating whether the list of servers is removed from the document.
    /// </summary>
    public bool RemoveServerList { get; set; } = true;
    /// <summary>
    /// Gets or sets a value indicating whether the simple authentication is described in the document.
    /// </summary>
    public bool AddSimpleAuthentication { get; set; } = false;
    /// <summary>
    /// Gets or sets the name of the configuration section with the simple authentication settings.
    /// </summary>
    public string SimpleAuthenticationSectionName { get; set; } = "JwtSettings";
    /// <summary>
    /// Gets or sets a value indicating whether the Keycloak authentication is described in the document.
    /// </summary>
    public bool AddKeyCloakAuthentication { get; set; } = false;
    /// <summary>
    /// Gets or sets a value indicating whether the <c>Accept-Language</c> header is added to every operation.
    /// </summary>
    public bool AddAcceptLanguageHeader { get; set; } = false;
    /// <summary>
    /// Gets or sets a value indicating whether a default problem details response is added to every operation.
    /// </summary>
    public bool AddDefaultProblemDetailsResponse { get; set; } = true;
    /// <summary>
    /// Gets or sets a value indicating whether the registered extra parameters are added to every operation.
    /// </summary>
    public bool AddOperationParameters { get; set; } = false;
    /// <summary>
    /// Gets or sets a value indicating whether numbers serialized as strings are described as such.
    /// </summary>
    public bool WriteNumberAsString { get; set; } = false;
    /// <summary>
    /// Gets or sets a value indicating whether the query string parameters are described in camel case.
    /// </summary>
    public bool DescribeAllParametersInCamelCase { get; set; } = false;
    /// <summary>
    /// Gets or sets a value indicating whether examples are added for time schemas.
    /// </summary>
    public bool AddTimeExamples { get; set; } = false;
}