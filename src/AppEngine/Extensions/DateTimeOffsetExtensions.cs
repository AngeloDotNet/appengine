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
        /// <param name="zone">The target time zone; when <see langword="null"/> the value keeps its own offset.</param>
        /// <returns>The date part as a <see cref="DateOnly"/>.</returns>
        public DateOnly ToDateOnly(TimeZoneInfo? zone = null)
        {
            var inTargetZone = zone is null ? dateTimeOffset : TimeZoneInfo.ConvertTime(dateTimeOffset, zone);
            return DateOnly.FromDateTime(inTargetZone.DateTime);
        }

        /// <summary>
        /// Converts the value to the given time zone and extracts its time part.
        /// </summary>
        /// <param name="zone">The target time zone; when <see langword="null"/> the value keeps its own offset.</param>
        /// <returns>The time part as a <see cref="TimeOnly"/>.</returns>
        public TimeOnly ToTimeOnly(TimeZoneInfo? zone = null)
        {
            var inTargetZone = zone is null ? dateTimeOffset : TimeZoneInfo.ConvertTime(dateTimeOffset, zone);
            return TimeOnly.FromDateTime(inTargetZone.DateTime);
        }
    }
}