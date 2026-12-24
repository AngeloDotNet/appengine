using AppEngine.Tools.TimeZoneService.Interfaces;

namespace AppEngine.Tools.TimeZoneService;

/// <summary>
/// Time provider whose local time zone is the one requested by the client.
/// </summary>
public class ClientTimeProvider(ITimeZoneService timeZoneService) : TimeProvider
{
    /// <inheritdoc />
    public override TimeZoneInfo LocalTimeZone => timeZoneService.GetTimeZone() ?? TimeZoneInfo.Utc;
}