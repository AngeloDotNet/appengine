namespace AppEngine.EFCore.Locking.Tests;

// Un test che richiede un SQL Server vero, indicato con TestSqlServer__ConnectionString (senza database).
// Senza server risulta saltato, con il motivo: SQL Server non c'è su tutti i PC né nella CI (CLAUDE.md).
internal sealed class SqlServerFactAttribute : FactAttribute
{
    public const string Variable = "TestSqlServer__ConnectionString";

    public SqlServerFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(Variable)))
        {
            Skip = $"No SQL Server: set {Variable} to run this test."; // kit-allow: test-skip — il server è facoltativo, deciso dall'utente il 2026-12-29
        }
    }
}
