using System.Linq.Expressions;
using AppEngine.EFCore.Entities.Interfaces;
using Microsoft.EntityFrameworkCore;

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
}
