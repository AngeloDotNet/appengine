using AppEngine.EFCore.Entities.Interfaces;
using AppEngine.EFCore.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AppEngine.EFCore.Interceptors;

/// <summary>
/// EF Core interceptor that turns the deletion of <see cref="Entities.Interfaces.ISoftDelete"/> entities into a logical deletion,
/// both on <c>SaveChanges</c> and on <c>SaveChangesAsync</c>. It also sets the update properties of <see cref="IAuditable"/> entities.
/// </summary>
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

        // La lista va materializzata prima di cambiare lo stato delle voci
        var deleted = dbContext.ChangeTracker.Entries<ISoftDelete>().Where(e => e.State is EntityState.Deleted).ToList();

        foreach (var entry in deleted)
        {
            entry.State = EntityState.Modified;
            entry.Property(p => p.IsDeleted).CurrentValue = true;
            entry.Property(p => p.DeletedAt).CurrentValue = utcNow;
            entry.Property(p => p.DeletedBy).CurrentValue = userName;

            if (entry.Entity is IAuditable)
            {
                entry.Property(nameof(IAuditable.UpdatedAt)).CurrentValue = utcNow;
                entry.Property(nameof(IAuditable.UpdatedBy)).CurrentValue = userName;
            }
        }
    }
}
