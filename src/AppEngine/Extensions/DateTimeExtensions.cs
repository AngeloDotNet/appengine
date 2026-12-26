namespace AppEngine.Extensions;

/// <summary>
/// Provides extension methods for <see cref="DateTime"/>.
/// </summary>
public static class DateTimeExtensions
{
    /// <summary>
    /// Extracts the date part of the value.
    /// </summary>
    /// <param name="dateTime">The value to convert.</param>
    /// <returns>The date part as a <see cref="DateOnly"/>.</returns>
    public static DateOnly ToDateOnly(this DateTime dateTime) => DateOnly.FromDateTime(dateTime);

    /// <summary>
    /// Extracts the time part of the value.
    /// </summary>
    /// <param name="dateTime">The value to convert.</param>
    /// <returns>The time part as a <see cref="TimeOnly"/>.</returns>
    public static TimeOnly ToTimeOnly(this DateTime dateTime) => TimeOnly.FromDateTime(dateTime);
}