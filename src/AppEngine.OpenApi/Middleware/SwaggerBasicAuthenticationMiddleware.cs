using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using AppEngine.OpenApi.Extensions;
using AppEngine.OpenApi.Settings;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Microsoft.Net.Http.Headers;

namespace AppEngine.OpenApi.Middleware;

/// <summary>
/// Middleware that protects the Swagger endpoints with HTTP basic authentication.
/// </summary>
public class SwaggerBasicAuthenticationMiddleware(RequestDelegate next, IOptions<SwaggerSettings> settingsOptions)
{
    private readonly SwaggerSettings settings = settingsOptions.Value;

    /// <summary>
    /// Challenges the request for credentials when it targets Swagger and a user name and password are configured; otherwise invokes the next middleware.
    /// </summary>
    /// <param name="context">The HTTP context of the current request.</param>
    /// <returns>A task that represents the completion of the request processing.</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        var isAuthenticationRequired = (context.Request.Path == "/index.html"
            || context.Request.Path.StartsWithSegments("/swagger")) && !string.IsNullOrWhiteSpace(settings.UserName) && !string.IsNullOrWhiteSpace(settings.Password);

        if (!isAuthenticationRequired)
        {
            await next.Invoke(context);
            return;
        }

        string? authenticationHeader = context.Request.Headers[HeaderNames.Authorization];

        if (HasValidCredentials(authenticationHeader))
        {
            await next.Invoke(context);
            return;
        }

        context.Response.Headers.WWWAuthenticate = new StringValues("Basic");
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
    }

    /// <summary>
    /// Checks the Basic credentials of the request header. A malformed header is refused, never raised as an exception.
    /// </summary>
    /// <param name="authenticationHeader">The raw Authorization header, if any.</param>
    /// <returns>True when the user name and the password both match the configured ones.</returns>
    private bool HasValidCredentials(string? authenticationHeader)
    {
        if (!AuthenticationHeaderValue.TryParse(authenticationHeader, out var header)
            || !string.Equals(header.Scheme, "Basic", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrEmpty(header.Parameter))
        {
            return false;
        }

        var parameter = header.Parameter;
        var buffer = new byte[(parameter.Length * 3 / 4) + 3];

        if (!Convert.TryFromBase64String(parameter, buffer, out var written))
        {
            return false;
        }

        var credentials = Encoding.UTF8.GetString(buffer, 0, written);
        var separatorIndex = credentials.IndexOf(':', StringComparison.Ordinal);

        if (separatorIndex < 0)
        {
            return false;
        }

        var userName = credentials[..separatorIndex];
        var password = credentials[(separatorIndex + 1)..];

        // I due confronti non si interrompono a vicenda, così il tempo non rivela quale campo è sbagliato.
        var userNameMatches = CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(userName), Encoding.UTF8.GetBytes(settings.UserName ?? string.Empty));
        var passwordMatches = CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(password), Encoding.UTF8.GetBytes(settings.Password ?? string.Empty));

        return userNameMatches & passwordMatches;
    }
}
