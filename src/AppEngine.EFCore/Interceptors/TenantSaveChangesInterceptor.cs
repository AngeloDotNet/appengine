namespace AppEngine.EFCore.Interceptors;

/// <summary>
/// EF Core interceptor that assigns the current tenant to new <see cref="ITenantEntity{TTenantId}"/> entities and rejects
/// writes without a tenant or for another tenant. The tenant is the one of the <see cref="ITenantContext{TTenantId}"/> being saved.
/// </summary>
/// <remarks><c>ExecuteUpdate</c> and <c>ExecuteDelete</c> do not go through interceptors: only the query filter applies to them.</remarks>
/// <typeparam name="TTenantId">The tenant identifier type.</typeparam>
public sealed class TenantSaveChangesInterceptor<TTenantId> : SaveChangesInterceptor where TTenantId : IEquatable<TTenantId>
{
    /// <inheritdoc />
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Apply(eventData.Context);

        return base.SavingChanges(eventData, result);
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Apply(eventData.Context);

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void Apply(DbContext? dbContext)
    {
        if (dbContext is null)
        {
            return;
        }

        var entries = dbContext.ChangeTracker.Entries<ITenantEntity<TTenantId>>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();

        if (entries.Count == 0)
        {
            return;
        }

        if (dbContext is not ITenantContext<TTenantId> tenantContext)
        {
            throw new InvalidOperationException($"{dbContext.GetType().Name} must implement ITenantContext<{typeof(TTenantId).Name}>.");
        }

        var tenant = tenantContext.CurrentTenant;

        if (!tenant.HasTenant)
        {
            throw new TenantViolationException("Tenant data cannot be written without a current tenant.");
        }

        var tenantId = tenant.TenantId!;

        foreach (var entry in entries)
        {
            var property = entry.Property(e => e.TenantId);

            // Senza il filtro le letture non sarebbero isolate: meglio fermarsi
            if (property.Metadata.FindAnnotation(TenantAnnotation.Name) is null)
            {
                throw new InvalidOperationException($"{entry.Metadata.DisplayName()} has no tenant query filter: " +
                    "call ApplyTenantQueryFilter at the end of OnModelCreating.");
            }

            if (entry.State is EntityState.Added && IsUnassigned(property.CurrentValue))
            {
                property.CurrentValue = tenantId;
            }

            // Il valore originale è quello letto dal database (o dichiarato da chi ha agganciato l'entità)
            var owned = tenantId.Equals(property.CurrentValue)
                && (entry.State is EntityState.Added || tenantId.Equals(property.OriginalValue));

            if (!owned)
            {
                throw new TenantViolationException();
            }
        }
    }

    // Una stringa vuota è il valore iniziale tipico di una proprietà string non annullabile
    private static bool IsUnassigned(TTenantId? value)
        => value is null or "" || EqualityComparer<TTenantId>.Default.Equals(value, default);
}
