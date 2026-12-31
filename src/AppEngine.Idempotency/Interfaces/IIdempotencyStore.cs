namespace AppEngine.Idempotency.Interfaces;

/// <summary>
/// Store of the idempotency keys and of the responses saved for them.
/// </summary>
/// <remarks>
/// An exception thrown by <see cref="ReserveAsync"/> means that the store cannot be used: the request gets 503 and the
/// operation does not run.
/// </remarks>
public interface IIdempotencyStore
{
    /// <summary>
    /// Takes the key if nobody holds it, as a single atomic operation.
    /// </summary>
    /// <param name="key">The key, already scoped to the user, the method and the path.</param>
    /// <param name="owner">An opaque identifier of the user, to limit the space each user can take.</param>
    /// <param name="fingerprint">The fingerprint of the request.</param>
    /// <param name="lifetime">The longest the reservation lasts. A store can use a shorter time and renew it while the request runs.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A new reservation, or the content already stored under the key.</returns>
    Task<IdempotencyReservation> ReserveAsync(string key, string owner, string fingerprint, TimeSpan lifetime, CancellationToken cancellationToken);

    /// <summary>
    /// Saves the response of the request that holds the key.
    /// </summary>
    /// <param name="key">The scoped key.</param>
    /// <param name="token">The token of the reservation: nothing changes when the key is held by someone else.</param>
    /// <param name="response">The response to save.</param>
    /// <param name="lifetime">How long the response is remembered.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that ends when the response is saved.</returns>
    Task CompleteAsync(string key, string token, IdempotentResponse response, TimeSpan lifetime, CancellationToken cancellationToken);

    /// <summary>
    /// Frees the key, so that the same request can run again.
    /// </summary>
    /// <param name="key">The scoped key.</param>
    /// <param name="token">The token of the reservation: nothing changes when the key is held by someone else.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that ends when the key is free.</returns>
    Task ReleaseAsync(string key, string token, CancellationToken cancellationToken);
}
