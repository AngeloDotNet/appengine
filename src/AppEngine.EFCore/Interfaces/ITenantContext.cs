namespace AppEngine.EFCore.Interfaces;

/// <summary>
/// Implemented by a database context that isolates the data of its <see cref="ITenantEntity{TTenantId}"/> entities by tenant.
/// </summary>
/// <typeparam name="TTenantId">The tenant identifier type.</typeparam>
public interface ITenantContext<TTenantId> where TTenantId : IEquatable<TTenantId>
{
    /// <summary>
    /// Gets the tenant used by the query filter and by the save interceptor of this context.
    /// </summary>
    ICurrentTenant<TTenantId> CurrentTenant { get; }
}
