using AppEngine.Localization.Interfaces;

namespace AppEngine.Localization;

/// <summary>
/// Time provider whose local time zone is the one requested by the client.
/// </summary>
/// <param name="timeZoneService">The service that reads the time zone of the client.</param>
/// <param name="timeProvider">The clock to use; <see cref="TimeProvider.System"/> when not provided.</param>
public class ClientTimeProvider(ITimeZoneService timeZoneService, TimeProvider? timeProvider = null) : TimeProvider
{
    private readonly TimeProvider clock = timeProvider ?? System;

    /// <inheritdoc />
    public override TimeZoneInfo LocalTimeZone => timeZoneService.GetTimeZone() ?? TimeZoneInfo.Utc;

    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow() => clock.GetUtcNow();

    /// <inheritdoc />
    public override long GetTimestamp() => clock.GetTimestamp();

    /// <inheritdoc />
    public override long TimestampFrequency => clock.TimestampFrequency;

    /// <inheritdoc />
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        => clock.CreateTimer(callback, state, dueTime, period);
}
