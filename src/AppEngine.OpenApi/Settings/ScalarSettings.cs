using Scalar.AspNetCore;

namespace AppEngine.OpenApi.Settings;

/// <summary>
/// Settings of the Scalar API reference.
/// </summary>
public class ScalarSettings
{
    /// <summary>
    /// Gets or sets the title of the page.
    /// </summary>
    public string Title { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets a value indicating whether the dark mode is used.
    /// </summary>
    public bool DarkMode { get; set; } = true;
    /// <summary>
    /// Gets or sets a value indicating whether the sidebar is shown.
    /// </summary>
    public bool ShowSidebar { get; set; } = true;
    /// <summary>
    /// Gets or sets when the developer tools are shown.
    /// </summary>
    public DeveloperToolsVisibility ShowDeveloperToolsVisibility { get; set; } = DeveloperToolsVisibility.Never;
    /// <summary>
    /// Gets or sets the theme.
    /// </summary>
    public ScalarTheme Theme { get; set; } = ScalarTheme.Mars;
    /// <summary>
    /// Gets or sets the target language of the code samples.
    /// </summary>
    public ScalarTarget Target { get; set; } = ScalarTarget.CSharp;
    /// <summary>
    /// Gets or sets the client library of the code samples.
    /// </summary>
    public ScalarClient Client { get; set; } = ScalarClient.HttpClient;
}