using AppEngine.EFCore.Entities.Interfaces;
using AppEngine.EFCore.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AppEngine.EFCore.Interceptors;

/// <summary>
/// EF Core interceptor that fills the <see cref="Entities.Interfaces.IAuditable"/> properties of added and modified entities,
/// both on <c>SaveChanges</c> and on <c>SaveChangesAsync</c>.
/// </summary>
/// <param name="currentUserService">Provides the name of the current user.</param>
/// <param name="timeProvider">Provides the current time; the system clock when <see langword="null"/>.</param>
public class AuditSaveChangesInterceptor(ICurrentUserService currentUserService, TimeProvider? timeProvider = null) : SaveChangesInterceptor
{
    private readonly ICurrentUserService currentUserService = currentUserService ?? throw new ArgumentNullException(nameof(currentUserService));
    private readonly TimeProvider timeProvider = timeProvider ?? TimeProvider.System;

    /// <inheritdoc />
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Audit(eventData.Context);

        return base.SavingChanges(eventData, result);
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Audit(eventData.Context);

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Audit(DbContext? dbContext)
    {
        if (dbContext is null)
        {
            return;
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var userName = currentUserService.UserName ?? "System";

        foreach (var entry in dbContext.ChangeTracker.Entries<IAuditable>())
        {
            if (entry.State is EntityState.Added)
            {
                entry.Property(p => p.CreatedAt).CurrentValue = utcNow;
                entry.Property(p => p.CreatedBy).CurrentValue = userName;
            }

            if (entry.State is EntityState.Modified)
            {
                entry.Property(p => p.UpdatedAt).CurrentValue = DeletionTime(entry.Entity, dbContext) ?? utcNow;
                entry.Property(p => p.UpdatedBy).CurrentValue = userName;
            }
        }
    }

    // Se il salvataggio corrente sta cancellando logicamente l'entità, UpdatedAt deve coincidere con DeletedAt,
    // anche quando questo interceptor gira dopo quello del soft delete.
    private static DateTime? DeletionTime(IAuditable entity, DbContext dbContext)
    {
        if (entity is not ISoftDelete { DeletedAt: { } deletedAt })
        {
            return null;
        }

        var originalDeletedAt = dbContext.Entry(entity).Property(nameof(ISoftDelete.DeletedAt)).OriginalValue;

        return Equals(originalDeletedAt, deletedAt) ? null : deletedAt;
    }
}
