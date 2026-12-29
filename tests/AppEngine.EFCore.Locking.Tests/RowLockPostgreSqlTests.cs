using Npgsql;

namespace AppEngine.EFCore.Locking.Tests;

/// <summary>
/// Test del blocco di riga su PostgreSql.
/// </summary>
public sealed class RowLockPostgreSqlTests() : RowLockServerTests(PostgreSqlFactAttribute.Variable)
{
    protected override string LimitLockWait => "SET lock_timeout = '200ms'";

    protected override void AssertLockTimeout(Exception error) => Assert.Equal(PostgresErrorCodes.LockNotAvailable, Assert.IsType<PostgresException>(error).SqlState);

    protected override void UseServer(DbContextOptionsBuilder options, string server, string database)
        => options.UseNpgsql(new NpgsqlConnectionStringBuilder(server) { Database = database }.ConnectionString);

    [PostgreSqlFact]
    public Task LockedRow_MakesTheOtherTransactionWait_UntilCommit() => LockedRow_MakesTheOtherTransactionWait_UntilCommitCore();

    [PostgreSqlFact]
    public Task RowOfAnotherTenant_IsNeitherReturnedNorLocked() => RowOfAnotherTenant_IsNeitherReturnedNorLockedCore();

    [PostgreSqlFact]
    public Task DeletedMissingOrHostileKey_ReturnsNull() => DeletedMissingOrHostileKey_ReturnsNullCore();

    [PostgreSqlFact]
    public Task AlreadyTracked_IsRefreshedFromTheDatabase() => AlreadyTracked_IsRefreshedFromTheDatabaseCore();

    [PostgreSqlFact]
    public Task NoTrackingContext_SavesTheChangeToTheLockedRow() => NoTrackingContext_SavesTheChangeToTheLockedRowCore();

    [PostgreSqlFact]
    public Task TrackedWithABinaryKey_IsRefreshedFromTheDatabase() => TrackedWithABinaryKey_IsRefreshedFromTheDatabaseCore();

    [PostgreSqlFact]
    public Task TrackedWithPendingChanges_Throws() => TrackedWithPendingChanges_ThrowsCore();
}
