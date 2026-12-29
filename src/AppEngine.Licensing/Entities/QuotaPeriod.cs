namespace AppEngine.Licensing.Entities;

/// <summary>
/// How often the consumption of a quota starts again, in UTC.
/// </summary>
public enum QuotaPeriod
{
    /// <summary>The quota never starts again: it covers the whole license.</summary>
    None,

    /// <summary>Every calendar day.</summary>
    Day,

    /// <summary>Every calendar month.</summary>
    Month
}
