using AppEngine.EFCore.Entities.Interfaces;
using AppEngine.EFCore.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Metadata;

namespace AppEngine.EFCore.Interceptors;

/// <summary>
/// EF Core interceptor that turns the deletion of <see cref="Entities.Interfaces.ISoftDelete"/> entities into a logical deletion,
/// both on <c>SaveChanges</c> and on <c>SaveChangesAsync</c>. It also sets the update properties of <see cref="IAuditable"/> entities.
/// </summary>
/// <remarks>
/// The data related to a logically deleted entity is kept: owned types, dependents of required relationships and foreign keys of
/// optional relationships are not touched, while the <see cref="Entities.Interfaces.ISoftDelete"/> dependents reached by the cascade
/// are logically deleted too. A dependent that is not <see cref="Entities.Interfaces.ISoftDelete"/> and is removed or unlinked in the
/// same save as its principal keeps its data and its link, because this cannot be told apart from the effect of the cascade.
/// </remarks>
/// <param name="currentUserService">Provides the name of the current user.</param>
/// <param name="timeProvider">Provides the current time; the system clock when <see langword="null"/>.</param>
public class SoftDeleteInterceptor(ICurrentUserService currentUserService, TimeProvider? timeProvider = null) : SaveChangesInterceptor
{
    private readonly ICurrentUserService currentUserService = currentUserService ?? throw new ArgumentNullException(nameof(currentUserService));
    private readonly TimeProvider timeProvider = timeProvider ?? TimeProvider.System;

    /// <inheritdoc />
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        SoftDelete(eventData.Context);

        return base.SavingChanges(eventData, result);
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        SoftDelete(eventData.Context);

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void SoftDelete(DbContext? dbContext)
    {
        if (dbContext is null)
        {
            return;
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var userName = currentUserService.UserName ?? "System";

        // Con la cascata rimandata al salvataggio va forzata ora: dopo, il padre non risulta più cancellato
        if (dbContext.ChangeTracker.CascadeDeleteTiming is CascadeTiming.OnSaveChanges
            && dbContext.ChangeTracker.Entries<ISoftDelete>().Any(e => e.State is EntityState.Deleted))
        {
            dbContext.ChangeTracker.CascadeChanges();
        }

        // Le liste vanno materializzate prima di cambiare lo stato delle voci
        var entries = dbContext.ChangeTracker.Entries().ToList();
        var deleted = entries.Where(e => e.State is EntityState.Deleted && e.Entity is ISoftDelete).ToList();

        foreach (var entry in deleted)
        {
            entry.State = EntityState.Modified;
            entry.Property(nameof(ISoftDelete.IsDeleted)).CurrentValue = true;
            entry.Property(nameof(ISoftDelete.DeletedAt)).CurrentValue = utcNow;
            entry.Property(nameof(ISoftDelete.DeletedBy)).CurrentValue = userName;

            if (entry.Entity is IAuditable)
            {
                entry.Property(nameof(IAuditable.UpdatedAt)).CurrentValue = utcNow;
                entry.Property(nameof(IAuditable.UpdatedBy)).CurrentValue = userName;
            }
        }

        KeepRelatedData(deleted, entries, utcNow, userName);
    }

    // La cascata di EF Core scatta alla Remove: qui si annulla sui dati collegati alle entità cancellate logicamente
    private static void KeepRelatedData(IEnumerable<EntityEntry> softDeleted, IReadOnlyList<EntityEntry> entries, DateTime utcNow,
        string userName)
    {
        var principals = new Queue<EntityEntry>(softDeleted);

        while (principals.TryDequeue(out var principal))
        {
            foreach (var foreignKey in principal.Metadata.GetReferencingForeignKeys())
            {
                foreach (var dependent in entries.Where(e => IsDependentOf(e, principal, foreignKey)))
                {
                    if (dependent.State is EntityState.Deleted && dependent.Entity is not ISoftDelete)
                    {
                        Restore(dependent, utcNow, userName);
                        principals.Enqueue(dependent);
                    }
                    else if (dependent.State is EntityState.Modified && !foreignKey.IsRequired)
                    {
                        Reattach(dependent, foreignKey);
                    }
                }
            }
        }
    }

    // Si confronta il valore originale della chiave esterna, perché quello corrente può essere già stato azzerato
    private static bool IsDependentOf(EntityEntry dependent, EntityEntry principal, IForeignKey foreignKey)
        => foreignKey.DeclaringEntityType.IsAssignableFrom(dependent.Metadata)
            && foreignKey.Properties.Zip(foreignKey.PrincipalKey.Properties).All(pair => pair.Second.GetKeyValueComparer()
                .Equals(dependent.Property(pair.First).OriginalValue, principal.Property(pair.Second).CurrentValue));

    private static void Restore(EntityEntry entry, DateTime utcNow, string userName)
    {
        // Il passaggio a Unchanged accetta i valori correnti: le modifiche fatte prima della Remove vanno ripristinate
        var changes = entry.Properties
            .Where(p => !p.Metadata.IsKey() && !p.Metadata.GetValueComparer().Equals(p.CurrentValue, p.OriginalValue))
            .Select(p => (Property: p, p.OriginalValue))
            .ToList();

        entry.State = EntityState.Unchanged;

        foreach (var (property, originalValue) in changes)
        {
            property.OriginalValue = originalValue;
            property.IsModified = true;
        }

        if (changes.Count > 0 && entry.Entity is IAuditable)
        {
            entry.Property(nameof(IAuditable.UpdatedAt)).CurrentValue = utcNow;
            entry.Property(nameof(IAuditable.UpdatedBy)).CurrentValue = userName;
        }
    }

    // Una chiave assegnata a un altro padre resta com'è: si ripristina solo quella azzerata
    private static void Reattach(EntityEntry dependent, IForeignKey foreignKey)
    {
        var properties = foreignKey.Properties.Select(p => dependent.Property(p)).ToList();

        if (properties.Any(p => p.CurrentValue is null))
        {
            foreach (var property in properties)
            {
                property.CurrentValue = property.OriginalValue;
                property.IsModified = false;
            }
        }
    }
}
