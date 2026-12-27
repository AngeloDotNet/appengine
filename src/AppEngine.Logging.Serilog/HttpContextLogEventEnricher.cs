using Microsoft.AspNetCore.Http;
using Serilog.Core;
using Serilog.Events;

namespace AppEngine.Logging.Serilog;

/// <summary>
/// Serilog enricher that adds the level number, an HTTP request flag and, when available, the user name and user agent to every log event.
/// </summary>
public class HttpContextEnricher(IHttpContextAccessor httpContextAccessor) : ILogEventEnricher
{
    /// <summary>
    /// Adds the level number, the HTTP flag and, when available, the user name and user agent to the log event.
    /// </summary>
    /// <param name="logEvent">The log event to enrich.</param>
    /// <param name="propertyFactory">Factory used to create the event properties.</param>
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        var httpContext = httpContextAccessor.HttpContext;

        logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty("LevelNumber", (int)logEvent.Level));
        logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty("IsHttp", httpContext is not null));

        if (httpContext is null)
        {
            return;
        }

        var userName = httpContext.User?.Identity?.Name;

        if (!string.IsNullOrWhiteSpace(userName))
        {
            logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty("UserName", userName));
        }

        if (httpContext.Request?.Headers?.TryGetValue("User-Agent", out var userAgent) == true)
        {
            logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty("User-Agent", EscapeLineBreaks(userAgent.ToString())));
        }
    }

    /// <summary>
    /// Escapes CR and LF so that a header value cannot start a new line in plain-text log sinks.
    /// </summary>
    /// <param name="value">The raw value taken from the request header.</param>
    /// <returns>The value with CR and LF replaced by the visible sequences <c>\r</c> and <c>\n</c>.</returns>
    // Perché: un a capo nell'header farebbe comparire righe di log false (log forging), anche se il sink è testuale.
    private static string EscapeLineBreaks(string value) => value.Replace("\r", "\\r").Replace("\n", "\\n");
}