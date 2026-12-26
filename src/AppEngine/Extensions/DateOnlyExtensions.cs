namespace AppEngine.Extensions;

/// <summary>
/// Provides extension methods for <see cref="DateOnly"/>.
/// </summary>
public static class DateOnlyExtensions
{
    extension(DateOnly dateOnly)
    {
        /// <summary>
        /// Converts the date to a <see cref="DateTimeOffset"/> at midnight of the given time zone.
        /// </summary>
        /// <param name="zone">The time zone used to compute the offset; UTC when <see langword="null"/>.</param>
        /// <returns>The date at 00:00 with the offset of the time zone.</returns>
        public DateTimeOffset ToDateTimeOffset(TimeZoneInfo? zone = null)
        {
            var dateTime = dateOnly.ToDateTime(TimeOnly.MinValue);
            return new DateTimeOffset(dateTime, zone?.GetUtcOffset(dateTime) ?? TimeSpan.Zero);
        }
    }
}