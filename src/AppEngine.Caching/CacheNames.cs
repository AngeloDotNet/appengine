namespace AppEngine.Caching;

/// <summary>
/// The names of the named caches registered in a service collection.
/// </summary>
internal sealed class CacheNames
{
    // Configuration keys are case insensitive, so the names are too.
    public HashSet<string> Values { get; } = new(StringComparer.OrdinalIgnoreCase);
}
