namespace AppEngine.EFCore.Interfaces;

/// <summary>
/// Provides the tenant of the current operation.
/// </summary>
/// <typeparam name="TTenantId">The tenant identifier type.</typeparam>
public interface ICurrentTenant<TTenantId> where TTenantId : IEquatable<TTenantId>
{
    /// <summary>
    /// Gets whether there is a current tenant. Without one, tenant data can be neither read nor written.
    /// </summary>
    bool HasTenant { get; }

    /// <summary>
    /// Gets the identifier of the current tenant; meaningful only when <see cref="HasTenant"/> is <see langword="true"/>.
    /// </summary>
    TTenantId? TenantId { get; }
}
