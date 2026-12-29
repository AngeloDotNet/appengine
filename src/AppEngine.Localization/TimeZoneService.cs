namespace AppEngine.Localization;

/// <summary>
/// Reads the time zone requested by the client from the <c>x-time-zone</c> request header.
/// </summary>
public sealed class TimeZoneService(IHttpContextAccessor httpContextAccessor) : ITimeZoneService
{
    /// <summary>
    /// The name of the request header that carries the time zone identifier.
    /// </summary>
    public static readonly string HeaderKey = "x-time-zone";

    // Il più lungo identificativo IANA resta ben sotto questo limite
    private const int MaxTimeZoneIdLength = 64;

    private static readonly object CacheKey = new();

    /// <inheritdoc />
    public TimeZoneInfo? GetTimeZone()
    {
        var context = httpContextAccessor.HttpContext;

        if (context is null)
        {
            return null;
        }

        if (context.Items.TryGetValue(CacheKey, out var cached))
        {
            return (TimeZoneInfo?)cached;
        }

        var timeZone = FindTimeZone(GetTimeZoneHeaderValue());
        context.Items[CacheKey] = timeZone;

        return timeZone;
    }

    private static TimeZoneInfo? FindTimeZone(string? timeZoneId)
    {
        if (timeZoneId is null || timeZoneId.Length > MaxTimeZoneIdLength || timeZoneId.Contains("..", StringComparison.Ordinal))
        {
            return null;
        }

        // .NET risolve anche gli identificativi di Windows: si accettano solo quelli IANA
        return TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var timeZone) && timeZone.HasIanaId ? timeZone : null;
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