namespace AppEngine.Idempotency.Options;

/// <summary>
/// Settings of the idempotency of the requests, read from the <c>Idempotency</c> section.
/// </summary>
public sealed class IdempotencySettings
{
    /// <summary>
    /// The configuration section read by the package.
    /// </summary>
    public const string SectionName = "Idempotency";

    /// <summary>
    /// The request header that carries the key.
    /// </summary>
    public string HeaderName { get; set; } = "Idempotency-Key";

    /// <summary>
    /// How long a key and its response are remembered, in hours.
    /// </summary>
    public int KeyLifetimeHours { get; set; } = 24;

    /// <summary>
    /// The largest response body that is saved, in bytes. A retry of a larger response gets 409.
    /// </summary>
    public int MaxResponseBodyBytes { get; set; } = 1024 * 1024;

    /// <summary>
    /// The space the in-memory store can use, in bytes. When it is full, requests with a new key get 503.
    /// </summary>
    public long MemoryStoreMaxBytes { get; set; } = 100 * 1024 * 1024;

    /// <summary>
    /// The space a single user can take in the store, in bytes. Over it, that user's new keys get 503.
    /// </summary>
    public long MaxStoredBytesPerUser { get; set; } = 10 * 1024 * 1024;

    /// <summary>
    /// The prefix of the keys in a shared store: every application needs its own. The in-memory store ignores it.
    /// </summary>
    public string? KeyPrefix { get; set; }

    /// <summary>
    /// How long a shared store holds the key of a running request before it must be renewed, in seconds. It is also how
    /// long the key stays taken after the instance that runs the request stops. The in-memory store ignores it.
    /// </summary>
    public int ReservationSeconds { get; set; } = 60;

    /// <summary>
    /// The claim that identifies the user. When empty, <c>sub</c> and then the name identifier claim are used.
    /// </summary>
    public string? UserIdClaimType { get; set; }

    /// <summary>
    /// Claims whose values separate the keys, besides the user and the request host: for example the tenant.
    /// </summary>
    public IList<string> ScopeClaimTypes { get; set; } = [];

    /// <summary>
    /// Request headers whose values separate the keys, for example the one that selects the tenant.
    /// </summary>
    public IList<string> ScopeHeaderNames { get; set; } = [];

    /// <summary>
    /// Response headers saved and returned on a retry, besides <c>Content-Type</c>, <c>Content-Language</c>,
    /// <c>Content-Disposition</c>, <c>Location</c> and <c>ETag</c>.
    /// </summary>
    public IList<string> AdditionalReplayedHeaders { get; set; } = [];
}
