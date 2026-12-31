namespace AppEngine.Idempotency.Stores;

/// <summary>
/// The outcome of a request to take a key.
/// </summary>
/// <param name="Token">The token of the new reservation, or <see langword="null"/> when the key was already taken.</param>
/// <param name="Fingerprint">The fingerprint of the request that holds the key.</param>
/// <param name="Response">The saved response, or <see langword="null"/> while the request that holds the key is running.</param>
public sealed record IdempotencyReservation(string? Token, string Fingerprint, IdempotentResponse? Response);
