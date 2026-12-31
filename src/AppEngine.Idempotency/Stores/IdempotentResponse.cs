namespace AppEngine.Idempotency.Stores;

/// <summary>
/// A response saved for a key.
/// </summary>
/// <param name="StatusCode">The status code.</param>
/// <param name="Headers">The headers to return again.</param>
/// <param name="Body">The body, or <see langword="null"/> when it was too large to be saved.</param>
public sealed record IdempotentResponse(int StatusCode, IReadOnlyDictionary<string, string[]> Headers, byte[]? Body);
