using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

using IsolationLevel = System.Data.IsolationLevel;

namespace AppEngine.EFCore.Locking;

/// <summary>
/// Pessimistic locking of a single row, for SQL Server and PostgreSQL.
/// </summary>
public static class RowLock
{
    private const string SqlServerProvider = "Microsoft.EntityFrameworkCore.SqlServer";
    private const string PostgreSqlProvider = "Npgsql.EntityFrameworkCore.PostgreSQL";
    private const string KeyParameter = "@appengine_key";

    /// <summary>
    /// Reads an entity by primary key and locks its row until the current transaction ends, so that other
    /// transactions asking for the same row wait. Query filters apply: a row they already hide is neither returned nor locked.
    /// </summary>
    /// <remarks>
    /// The returned entity is tracked, also when the context queries without tracking. An instance already tracked
    /// is reloaded, with its owned values, with what is read under the lock. Only the row of the entity is locked,
    /// not the rows of related entities. When another transaction hides the row while this one waits for it, the
    /// result is <see langword="null"/> but the row stays locked until the transaction ends.
    /// </remarks>
    /// <typeparam name="TEntity">An entity with a single primary key, mapped to one table.</typeparam>
    /// <param name="dbContext">The context, with a transaction already started.</param>
    /// <param name="key">The primary key value, of the same type as the key property.</param>
    /// <param name="cancellationToken">Token used to cancel the operation, including the wait for the lock.</param>
    /// <returns>The entity, or <see langword="null"/> when no visible row has that key.</returns>
    /// <exception cref="InvalidOperationException">
    /// No transaction is active, the type is not an entity, or the tracked instance has unsaved changes.
    /// </exception>
    /// <exception cref="NotSupportedException">The provider or the mapping of the entity is not supported.</exception>
    public static async Task<TEntity?> FindForUpdateAsync<TEntity>(this DbContext dbContext, object key, CancellationToken cancellationToken = default)
        where TEntity : class
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(key);

        var entityType = dbContext.Model.FindEntityType(typeof(TEntity))
            ?? throw new InvalidOperationException($"'{typeof(TEntity).Name}' is not an entity of this context.");

        // Con questi livelli SQL Server terrebbe fino al commit il blocco condiviso della pre-lettura, e due transazioni
        // sulla stessa riga andrebbero in deadlock quando scrivono
        var releaseReadLock = dbContext.Database.CurrentTransaction?.GetDbTransaction().IsolationLevel
            is IsolationLevel.RepeatableRead or IsolationLevel.Serializable;

        var sql = BuildSql(dbContext, entityType, forUpdate: false, releaseReadLock);
        var lockingSql = BuildSql(dbContext, entityType, forUpdate: true);
        var property = entityType.FindPrimaryKey()!.Properties[0];

        if (!property.ClrType.IsInstanceOfType(key))
        {
            throw new ArgumentException($"The key of '{typeof(TEntity).Name}' is of type '{property.ClrType.Name}'.", nameof(key));
        }

        if (dbContext.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("FindForUpdateAsync needs an active transaction: without one the lock would end at once.");
        }

        return await ReadUnderLockAsync<TEntity>(dbContext, property, sql, lockingSql, key, cancellationToken);
    }

    // Separato dal testo SQL, che dipende dal motore: il resto si prova anche senza un server
    internal static async Task<TEntity?> ReadUnderLockAsync<TEntity>(DbContext dbContext, IProperty property, string sql,
        string lockingSql, object key, CancellationToken cancellationToken)
        where TEntity : class
    {
        var trackedEntries = dbContext.ChangeTracker.Entries<TEntity>().ToList();
        var trackedBefore = trackedEntries.Select(entry => (object)entry.Entity).ToHashSet(ReferenceEqualityComparer.Instance);
        var comparer = property.GetKeyValueComparer();
        var sameKey = trackedEntries.FirstOrDefault(entry => comparer.Equals(entry.Property(property.Name).CurrentValue, key));

        if (sameKey is not null)
        {
            ThrowIfChanged(dbContext, sameKey);
        }

        // Prima senza blocco: una riga nascosta dai filtri (altro tenant, cancellata) non va bloccata
        if (!await Query<TEntity>(dbContext, property, sql, key).AnyAsync(cancellationToken))
        {
            return null;
        }

        // Tracciata anche se il contesto legge senza tracciamento: le modifiche sotto blocco vanno salvate
        var locked = Query<TEntity>(dbContext, property, lockingSql, key).AsTracking();
        var entity = await locked.SingleOrDefaultAsync(cancellationToken);

        if (entity is null || !trackedBefore.Contains(entity))
        {
            return entity;
        }

        // La query restituisce l'istanza già tracciata con i valori di prima: vanno riletti. Il confronto è per istanza,
        // perché per il database sono uguali anche chiavi che per .NET non lo sono (per esempio maiuscole e minuscole)
        var entry = dbContext.Entry<TEntity>(entity);
        ThrowIfChanged(dbContext, entry);

        // I dati owned sono voci separate, che ReloadAsync non rilegge: si staccano e li ricarica la query
        var owned = OwnedEntries(dbContext, entry).ToList();

        foreach (var ownedEntry in owned)
        {
            ownedEntry.State = EntityState.Detached;
        }

        foreach (var navigation in entry.Navigations.Where(n => n.Metadata is INavigation { ForeignKey.IsOwnership: true, IsOnDependent: false }))
        {
            navigation.CurrentValue = null;
        }

        await entry.ReloadAsync(cancellationToken);

        return await locked.SingleOrDefaultAsync(cancellationToken);
    }

    private static void ThrowIfChanged(DbContext dbContext, EntityEntry entry)
    {
        if (entry.State is not EntityState.Unchanged || OwnedEntries(dbContext, entry).Any(owned => owned.State is not EntityState.Unchanged))
        {
            throw new InvalidOperationException("The entity has unsaved changes, which reading it again would lose.");
        }
    }

    // Si cercano tra le voci tracciate, non dalle navigazioni: un dato owned rimosso non è più raggiungibile da lì
    private static IEnumerable<EntityEntry> OwnedEntries(DbContext dbContext, EntityEntry owner)
    {
        foreach (var entry in dbContext.ChangeTracker.Entries().ToList())
        {
            if (entry.Metadata.FindOwnership() is not { } ownership || !ownership.PrincipalEntityType.IsAssignableFrom(owner.Metadata)
                || !ownership.Properties.Zip(ownership.PrincipalKey.Properties).All(pair => pair.Second.GetKeyValueComparer()
                    .Equals(entry.Property(pair.First.Name).CurrentValue, owner.Property(pair.Second.Name).CurrentValue)))
            {
                continue;
            }

            yield return entry;

            foreach (var nested in OwnedEntries(dbContext, entry))
            {
                yield return nested;
            }
        }
    }

    internal static string BuildSql(DbContext dbContext, IEntityType entityType, bool forUpdate, bool releaseReadLock = false)
    {
        var provider = dbContext.Database.ProviderName;

        if (provider is not (SqlServerProvider or PostgreSqlProvider))
        {
            throw new NotSupportedException($"Row locks are supported on SQL Server and PostgreSQL, not on '{provider}'.");
        }

        var key = entityType.FindPrimaryKey();
        var tableName = entityType.GetTableName();

        if (key is not { Properties.Count: 1 } || tableName is null
            || entityType.GetMappingFragments(StoreObjectType.Table).Any()
            || (entityType.GetMappingStrategy() is RelationalAnnotationNames.TptMappingStrategy or RelationalAnnotationNames.TpcMappingStrategy
                && (entityType.BaseType is not null || entityType.GetDirectlyDerivedTypes().Any())))
        {
            throw new NotSupportedException($"Row locks need an entity with a single key, mapped to one table: '{entityType.DisplayName()}' is not.");
        }

        var schema = entityType.GetSchema();
        var table = dbContext.Model.GetRelationalModel().FindTable(tableName, schema)!;
        var helper = dbContext.GetService<ISqlGenerationHelper>();

        // Colonne elencate dal modello, non «*»: su PostgreSQL la colonna di sistema xmin ne resterebbe fuori
        var columns = string.Join(", ", table.Columns.Select(column => helper.DelimitIdentifier(column.Name)));
        var keyColumn = helper.DelimitIdentifier(key.Properties[0].GetColumnName(StoreObjectIdentifier.Table(tableName, schema))!);
        var from = helper.DelimitIdentifier(tableName, schema);

        if (forUpdate && provider == SqlServerProvider)
        {
            from += " WITH (UPDLOCK, ROWLOCK)";
        }
        else if (releaseReadLock && provider == SqlServerProvider)
        {
            from += " WITH (READCOMMITTEDLOCK)";
        }

        var sql = $"SELECT {columns} FROM {from} WHERE {keyColumn} = {KeyParameter}";

        return forUpdate && provider == PostgreSqlProvider ? sql + " FOR UPDATE" : sql;
    }

    // Il parametro passa dal mapping della proprietà, che applica l'eventuale value converter; serve nuovo a ogni comando
    private static IQueryable<TEntity> Query<TEntity>(DbContext dbContext, IProperty property, string sql, object key)
        where TEntity : class
    {
        using var command = dbContext.Database.GetDbConnection().CreateCommand();
        var parameter = property.GetRelationalTypeMapping().CreateParameter(command, KeyParameter, key);

        return dbContext.Set<TEntity>().FromSqlRaw(sql, parameter);
    }
}
