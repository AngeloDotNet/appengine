namespace AppEngine.Security.Options;

/// <summary>
/// Configures the security headers added to the responses. A <see langword="null"/> or empty value leaves the header out.
/// </summary>
public sealed class SecurityHeadersOptions
{
    /// <summary>Gets or sets the <c>X-Content-Type-Options</c> value.</summary>
    public string? ContentTypeOptions { get; set; } = "nosniff";

    /// <summary>Gets or sets the <c>X-Frame-Options</c> value.</summary>
    public string? FrameOptions { get; set; } = "DENY";

    /// <summary>Gets or sets the <c>Referrer-Policy</c> value.</summary>
    public string? ReferrerPolicy { get; set; } = "no-referrer";

    /// <summary>Gets or sets the <c>Permissions-Policy</c> value.</summary>
    public string? PermissionsPolicy { get; set; } = "camera=(), geolocation=(), microphone=(), payment=(), usb=()";

    /// <summary>Gets or sets the <c>Content-Security-Policy</c> value of the responses that are not HTML.</summary>
    public string? ContentSecurityPolicy { get; set; } = "default-src 'none'; frame-ancestors 'none'";

    /// <summary>
    /// Gets or sets the <c>Content-Security-Policy</c> value of the HTML responses. The default blocks framing and
    /// plug-ins without restricting scripts and styles, so that documentation pages keep working.
    /// </summary>
    public string? HtmlContentSecurityPolicy { get; set; } = "frame-ancestors 'none'; base-uri 'self'; object-src 'none'";

    /// <summary>
    /// Gets or sets a value indicating whether responses to authenticated requests get <c>Cache-Control: no-store</c>
    /// when the application has not set <c>Cache-Control</c>.
    /// </summary>
    public bool NoStoreForAuthenticatedResponses { get; set; } = true;
}
