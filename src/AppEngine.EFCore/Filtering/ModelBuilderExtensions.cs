namespace AppEngine.EFCore.Filtering;

/// <summary>
/// Provides opt-in model configuration for the library entity contracts.
/// </summary>
public static class ModelBuilderExtensions
{
    /// <summary>
    /// The name of the query filter that hides logically deleted entities; pass it to <c>IgnoreQueryFilters</c> to read them.
    /// </summary>
    public const string SoftDeleteFilterName = "SoftDelete";

    /// <summary>
    /// Hides the logically deleted rows of every <see cref="ISoftDelete"/> entity in the model.
    /// Call it at the end of <c>OnModelCreating</c>. An entity that already has an unnamed query filter cannot receive a named one.
    /// </summary>
    /// <param name="modelBuilder">The model builder to configure.</param>
    /// <returns>The model builder, to allow chaining.</returns>
    public static ModelBuilder ApplySoftDeleteQueryFilter(this ModelBuilder modelBuilder)
    {
        // Il filtro si può dichiarare solo sulla radice di una gerarchia
        var entityTypes = modelBuilder.Model.GetEntityTypes()
            .Where(t => t.BaseType is null && !t.IsOwned() && typeof(ISoftDelete).IsAssignableFrom(t.ClrType))
            .ToList();

        foreach (var entityType in entityTypes)
        {
            var parameter = Expression.Parameter(entityType.ClrType, "entity");
            var filter = Expression.Lambda(Expression.Not(Expression.Property(parameter, nameof(ISoftDelete.IsDeleted))), parameter);

            modelBuilder.Entity(entityType.ClrType).HasQueryFilter(SoftDeleteFilterName, filter);
        }

        return modelBuilder;
    }

    /// <summary>
    /// The name of the query filter that isolates tenant data; pass it to <c>IgnoreQueryFilters</c> to read every tenant.
    /// </summary>
    public const string TenantFilterName = "Tenant";

    /// <summary>
    /// Limits every <see cref="ITenantEntity{TTenantId}"/> entity of the model to the tenant of the context that runs the query, and makes
    /// <c>TenantId</c> a concurrency token, so that an update or delete never reaches a row of another tenant.
    /// Without a current tenant no row is returned. Call it at the end of <c>OnModelCreating</c>.
    /// An entity that already has an unnamed query filter cannot receive a named one.
    /// </summary>
    /// <typeparam name="TTenantId">The tenant identifier type.</typeparam>
    /// <param name="modelBuilder">The model builder to configure.</param>
    /// <param name="context">The context being configured: pass <c>this</c>.</param>
    /// <returns>The model builder, to allow chaining.</returns>
    /// <exception cref="InvalidOperationException">A tenant entity uses another identifier type, or is not the root of its hierarchy.</exception>
    public static ModelBuilder ApplyTenantQueryFilter<TTenantId>(this ModelBuilder modelBuilder, ITenantContext<TTenantId> context)
        where TTenantId : IEquatable<TTenantId>
    {
        ArgumentNullException.ThrowIfNull(context);

        var tenantTypes = modelBuilder.Model.GetEntityTypes()
            .Where(t => !t.IsOwned() && IsTenantEntity(t.ClrType))
            .ToList();

        foreach (var entityType in tenantTypes)
        {
            if (!typeof(ITenantEntity<TTenantId>).IsAssignableFrom(entityType.ClrType))
            {
                throw new InvalidOperationException($"{entityType.ClrType.Name} does not implement ITenantEntity<{typeof(TTenantId).Name}>, " +
                    "the tenant identifier type of the context.");
            }

            if (entityType.BaseType is not null)
            {
                // Il filtro si dichiara solo sulla radice: un tipo derivato da una radice senza tenant resterebbe scoperto
                if (IsTenantEntity(entityType.BaseType.ClrType))
                {
                    continue;
                }

                throw new InvalidOperationException($"{entityType.ClrType.Name} is a tenant entity but the root of its hierarchy is not.");
            }

            var builder = modelBuilder.Entity(entityType.ClrType);
            var property = builder.Property(nameof(ITenantEntity<>.TenantId)).IsConcurrencyToken();
            property.HasAnnotation(TenantAnnotation.Name, true);

            createFilterMethod.MakeGenericMethod(entityType.ClrType, typeof(TTenantId))
                .Invoke(null, [builder, context]);
        }

        return modelBuilder;
    }

    private static readonly MethodInfo createFilterMethod =
        typeof(ModelBuilderExtensions).GetMethod(nameof(SetTenantFilter), BindingFlags.NonPublic | BindingFlags.Static)!;

    private static bool IsTenantEntity(Type type)
        => type.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ITenantEntity<>));

    private static void SetTenantFilter<TEntity, TTenantId>(EntityTypeBuilder builder, ITenantContext<TTenantId> context)
        where TEntity : class, ITenantEntity<TTenantId>
        where TTenantId : IEquatable<TTenantId>
    {
        // EF Core riconosce il contesto catturato e lo sostituisce con quello che esegue la query: il modello in cache
        // non resta legato al tenant del primo contesto
        Expression<Func<TEntity, bool>> filter =
            entity => context.CurrentTenant.HasTenant && entity.TenantId.Equals(context.CurrentTenant.TenantId!);

        builder.HasQueryFilter(TenantFilterName, (LambdaExpression)filter);
    }
}
