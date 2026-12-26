namespace AppEngine.Tools.Settings;

/// <summary>
/// Settings for the information shown in the API documentation.
/// </summary>
public class ApiDocsSettings
{
    /// <summary>
    /// Gets or sets the title of the API documentation.
    /// </summary>
    public string TitleInfoApiVersion { get; set; } = "Route Versioning Web API";
    /// <summary>
    /// Gets or sets the description of the API documentation.
    /// </summary>
    public string TextInfoApiVersion { get; set; } = "This is the API documentation for the MinimalApi.Template project.";
    /// <summary>
    /// Gets or sets the text appended to the description of a deprecated API version.
    /// </summary>
    public string TextApiDeprecated { get; set; } = " This API version has been deprecated.";
    /// <summary>
    /// Gets or sets a value indicating whether the link to the external documentation is shown.
    /// </summary>
    public bool EnabledExternalDocs { get; set; } = true;
    /// <summary>
    /// Gets or sets the text of the link to the external documentation.
    /// </summary>
    public string ExternalDocsText { get; set; } = "Find out more about this API";
    /// <summary>
    /// Gets or sets the address of the external documentation.
    /// </summary>
    public Uri ExternalDocsUri { get; set; } = new Uri("https://www.yourwebsite.com/api-docs");
    /// <summary>
    /// Gets or sets a value indicating whether the license information is shown.
    /// </summary>
    public bool EnabledLicense { get; set; } = true;
    /// <summary>
    /// Gets or sets the name of the license.
    /// </summary>
    public string LicenseText { get; set; } = "MIT License";
    /// <summary>
    /// Gets or sets the address of the license text.
    /// </summary>
    public Uri LicenseUri { get; set; } = new Uri("https://opensource.org/licenses/MIT");
}