namespace AppEngine.Tools.TimeZoneService.Interfaces;

/// <summary>
/// Provides the time zone requested by the client.
/// </summary>
public interface ITimeZoneService
{
    /// <summary>
    /// Gets the raw value of the time zone header of the current request.
    /// </summary>
    /// <returns>The header value, or <see langword="null"/> when it is missing.</returns>
    string? GetTimeZoneHeaderValue();
    /// <summary>
    /// Gets the time zone requested by the client.
    /// </summary>
    /// <returns>The time zone, or <see langword="null"/> when the header is missing or the zone is unknown.</returns>
    TimeZoneInfo? GetTimeZone();
}