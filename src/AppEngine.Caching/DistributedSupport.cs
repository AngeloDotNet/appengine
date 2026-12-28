namespace AppEngine.Caching;

/// <summary>
/// Records that a cache has a distributed level or a backplane, so that their settings are accepted.
/// </summary>
internal sealed record DistributedSupport(string OptionsName, bool Backplane);
