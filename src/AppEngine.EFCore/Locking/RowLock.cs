using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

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
    /// transactions asking for the same row wait. Query filters apply: a row they hide is neither returned nor locked.
    /// </summary>
    /// <remarks>
    /// An instance already tracked by the context is reloaded with the values read under the lock,
    /// unless the entity has owned types, which cannot be refreshed this way.
    /// Only the row of the entity is locked, not the rows of related entities.
    /// </remarks>
    /// <typeparam name="TEntity">An entity with a single primary key, mapped to one table.</typeparam>
    /// <param name="dbContext">The context, with a transaction already started.</param>
    /// <param name="key">The primary key value, of the same type as the key property.</param>
    /// <param name="cancellationToken">Token used to cancel the operation, including the wait for the lock.</param>
    /// <returns>The entity, or <see langword="null"/> when no visible row has that key.</returns>
    /// <exception cref="InvalidOperationException">
    /// No transaction is active, the type is not an entity, or the tracked instance has unsaved changes or owned types.
    /// </exception>
    /// <exception cref="NotSupportedException">The provider or the mapping of the entity is not supported.</exception>
    public static async Task<TEntity?> FindForUpdateAsync<TEntity>(this DbContext dbContext, object key, CancellationToken cancellationToken = default)
        where TEntity : class
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(key);

        var entityType = dbContext.Model.FindEntityType(typeof(TEntity))
            ?? throw new InvalidOperationException($"'{typeof(TEntity).Name}' is not an entity of this context.");

        var sql = BuildSql(dbContext, entityType, forUpdate: false);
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

        // Le istanze già tracciate: la chiave non si confronta qui, perché il database decide da sé quali coincidono
        var known = dbContext.ChangeTracker.Entries<TEntity>().Select(entry => entry.Entity).ToHashSet<TEntity>(ReferenceEqualityComparer.Instance);

        // Prima senza blocco: una riga nascosta dai filtri (altro tenant, cancellata) non va bloccata
        if (!await Query<TEntity>(dbContext, property, sql, key).AnyAsync(cancellationToken))
        {
            return null;
        }

        // Tracciata anche se il contesto non traccia: altrimenti le modifiche alla riga bloccata non si salvano
        var entity = await Query<TEntity>(dbContext, property, lockingSql, key).AsTracking().SingleOrDefaultAsync(cancellationToken);

        // La query restituisce l'istanza già tracciata con i valori di prima: vanno riletti
        if (entity is not null && known.Contains(entity))
        {
            var entry = dbContext.Entry(entity);

            if (entry.State is not EntityState.Unchanged)
            {
                throw new InvalidOperationException("The entity has unsaved changes, which reading it again would lose.");
            }

            // La rilettura non aggiorna le parti owned: si calcolerebbe su valori vecchi
            if (entry.Metadata.GetNavigations().Any(navigation => navigation.TargetEntityType.IsOwned()))
            {
                throw new InvalidOperationException(
                    "The entity is already tracked and has owned values, which reading it again would not refresh: load it only with FindForUpdateAsync.");
            }

            await entry.ReloadAsync(cancellationToken);
        }

        return entity;
    }

    internal static string BuildSql(DbContext dbContext, IEntityType entityType, bool forUpdate)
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
