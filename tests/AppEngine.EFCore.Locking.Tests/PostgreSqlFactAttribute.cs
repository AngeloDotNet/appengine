namespace AppEngine.EFCore.Locking.Tests;

// Un test che richiede un PostgreSQL vero, indicato con TestPostgreSql__ConnectionString (senza database).
// Senza server risulta saltato, con il motivo: PostgreSQL non c'è su tutti i PC né nella CI (CLAUDE.md).
internal sealed class PostgreSqlFactAttribute : FactAttribute
{
    public const string Variable = "TestPostgreSql__ConnectionString";

    public PostgreSqlFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(Variable)))
        {
            Skip = $"No PostgreSQL: set {Variable} to run this test."; // kit-allow: test-skip — il server è facoltativo, deciso dall'utente il 2026-12-29
        }
    }
}
