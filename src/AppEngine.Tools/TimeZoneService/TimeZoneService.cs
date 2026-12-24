using AppEngine.Tools.TimeZoneService.Interfaces;
using Microsoft.AspNetCore.Http;

namespace AppEngine.Tools.TimeZoneService;

/// <summary>
/// Reads the time zone requested by the client from the <c>x-time-zone</c> request header.
/// </summary>
public class TimeZoneService(IHttpContextAccessor httpContextAccessor) : ITimeZoneService
{
    /// <summary>
    /// The name of the request header that carries the time zone identifier.
    /// </summary>
    public static readonly string HeaderKey = "x-time-zone";

    /// <inheritdoc />
    public TimeZoneInfo? GetTimeZone()
    {
        var timeZoneId = GetTimeZoneHeaderValue();

        if (timeZoneId is null || !TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var timeZoneInfo))
        {
            return null;
        }

        return timeZoneInfo;
    }

    /// <inheritdoc />
    public string? GetTimeZoneHeaderValue()
    {
        if (httpContextAccessor.HttpContext?.Request?.Headers?.TryGetValue(HeaderKey, out var timeZone) == true)
        {
            return timeZone.ToString();
        }

        return null;
    }
}