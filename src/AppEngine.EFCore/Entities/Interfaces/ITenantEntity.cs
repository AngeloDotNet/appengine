namespace AppEngine.EFCore.Entities.Interfaces;

/// <summary>
/// Defines an entity that belongs to a tenant.
/// </summary>
public interface ITenantEntity<TTenantId> where TTenantId : IEquatable<TTenantId>
{
    /// <summary>
    /// Gets or sets the identifier of the tenant that owns the entity.
    /// </summary>
    TTenantId TenantId { get; set; }
}
