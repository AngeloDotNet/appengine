namespace AppEngine.Extensions;

/// <summary>
/// Provides extension methods for <see cref="TimeSpan"/>.
/// </summary>
public static class TimeSpanExtensions
{
    extension(TimeSpan timeSpan)
    {
        /// <summary>
        /// Converts the time span to a time of day.
        /// </summary>
        /// <returns>The equivalent <see cref="TimeOnly"/>.</returns>
        public TimeOnly ToTimeOnly() => TimeOnly.FromTimeSpan(timeSpan);
    }
}