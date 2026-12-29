using System.Data.Common;

namespace AppEngine.EFCore.ExceptionHandling;

// Riconosce il duplicato di chiave o di indice unico dal codice del motore, senza dipendere dai provider
internal static class UniqueViolation
{
    /// <summary>Tells whether the save failed because of a duplicate key or unique index value.</summary>
    public static bool IsUniqueViolation(this DbUpdateException exception) => exception.InnerException is DbException error
        && (error.SqlState == "23505" // PostgreSQL
            || error.GetType().FullName switch
            {
                "Microsoft.Data.SqlClient.SqlException" => CodeOf(error, "Number") is 2601 or 2627,
                // Chiave primaria, indice unico, rowid
                "Microsoft.Data.Sqlite.SqliteException" => CodeOf(error, "SqliteExtendedErrorCode") is 1555 or 2067 or 2579,
                _ => false
            });

    private static int? CodeOf(DbException error, string property) => error.GetType().GetProperty(property)?.GetValue(error) as int?;
}
