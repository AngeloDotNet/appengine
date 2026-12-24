namespace AppEngine.Extensions;

/// <summary>
/// Provides extension methods for <see cref="DateTimeOffset"/>.
/// </summary>
public static class DateTimeOffsetExtensions
{
    extension(DateTimeOffset dateTimeOffset)
    {
        /// <summary>
        /// Converts the value to the given time zone and extracts its date part.
        /// </summary>
        /// <param name="zone">The target time zone; UTC when <see langword="null"/>.</param>
        /// <returns>The date in the target time zone.</returns>
        public DateOnly ToDateOnly(TimeZoneInfo? zone = null)
        {
            var inTargetZone = TimeZoneInfo.ConvertTime(dateTimeOffset, zone ?? TimeZoneInfo.Utc);
            return DateOnly.FromDateTime(inTargetZone.Date);
        }

        /// <summary>
        /// Extracts the time part of the value.
        /// </summary>
        /// <param name="zone">Currently ignored: the time is taken from the value's own offset.</param>
        /// <returns>The time part as a <see cref="TimeOnly"/>.</returns>
        public TimeOnly ToTimeOnly(TimeZoneInfo? zone = null)
        {
            return TimeOnly.FromDateTime(dateTimeOffset.DateTime);
        }
    }
}