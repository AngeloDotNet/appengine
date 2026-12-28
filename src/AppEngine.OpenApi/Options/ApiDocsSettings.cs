namespace AppEngine.OpenApi.Options;

/// <summary>
/// Settings for the information shown in the API documentation.
/// </summary>
public sealed class ApiDocsSettings
{
    /// <summary>
    /// Gets or sets the title of the API documentation. The default is a neutral title.
    /// </summary>
    public string TitleInfoApiVersion { get; set; } = "API";
    /// <summary>
    /// Gets or sets the description of the API documentation. Empty by default, so no description is published until configured.
    /// </summary>
    public string TextInfoApiVersion { get; set; } = string.Empty;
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
    public string ExternalDocsText { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets the address of the external documentation. When <see langword="null"/>, no external documentation link is published.
    /// </summary>
    public Uri? ExternalDocsUri { get; set; }
    /// <summary>
    /// Gets or sets a value indicating whether the license information is shown. It is published only when <see cref="LicenseText"/> is set.
    /// </summary>
    public bool EnabledLicense { get; set; } = true;
    /// <summary>
    /// Gets or sets the name of the license. Empty by default, so no license is published until configured.
    /// </summary>
    public string LicenseText { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets the address of the license text.
    /// </summary>
    public Uri? LicenseUri { get; set; }
}