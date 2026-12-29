namespace AppEngine.Licensing.Interfaces;

/// <summary>
/// Consumes the quotas of the licenses.
/// </summary>
/// <remarks>
/// The organization license that includes the quota is charged first, otherwise the license of the user; among
/// several, the one that started last. The consumption is saved at once, in its own transaction.
/// </remarks>
public interface IQuotaService
{
    /// <summary>
    /// Consumes units of a quota, all or none, within the limit of the license and the cap of the user.
    /// </summary>
    /// <param name="user">The principal.</param>
    /// <param name="quota">The code of the quota.</param>
    /// <param name="amount">The units, at least one.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The outcome, with the receipt when granted.</returns>
    Task<QuotaResult> ConsumeAsync(ClaimsPrincipal user, string quota, long amount = 1, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gives back what an operation consumed; call it once for each receipt.
    /// </summary>
    /// <param name="receipt">The receipt of the consumption.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task that completes when the units are back.</returns>
    Task RefundAsync(QuotaReceipt receipt, CancellationToken cancellationToken = default);
}
