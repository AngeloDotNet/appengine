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
            logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty("User-Agent", userAgent.ToString()));
        }
    }
}