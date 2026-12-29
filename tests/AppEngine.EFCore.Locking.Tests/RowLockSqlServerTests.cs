using Microsoft.Data.SqlClient;

namespace AppEngine.EFCore.Locking.Tests;

/// <summary>
/// Test del blocco di riga su SqlServer.
/// </summary>
public sealed class RowLockSqlServerTests() : RowLockServerTests(SqlServerFactAttribute.Variable)
{
    protected override string LimitLockWait => "SET LOCK_TIMEOUT 200";

    protected override void AssertLockTimeout(Exception error) => Assert.Equal(1222, Assert.IsType<SqlException>(error).Number);

    protected override void UseServer(DbContextOptionsBuilder options, string server, string database)
        => options.UseSqlServer(new SqlConnectionStringBuilder(server) { InitialCatalog = database }.ConnectionString);

    [SqlServerFact]
    public Task LockedRow_MakesTheOtherTransactionWait_UntilCommit() => LockedRow_MakesTheOtherTransactionWait_UntilCommitCore();

    [SqlServerFact]
    public Task RowOfAnotherTenant_IsNeitherReturnedNorLocked() => RowOfAnotherTenant_IsNeitherReturnedNorLockedCore();

    [SqlServerFact]
    public Task DeletedMissingOrHostileKey_ReturnsNull() => DeletedMissingOrHostileKey_ReturnsNullCore();

    [SqlServerFact]
    public Task AlreadyTracked_IsRefreshedFromTheDatabase() => AlreadyTracked_IsRefreshedFromTheDatabaseCore();

    [SqlServerFact]
    public Task NoTrackingContext_SavesTheChangeToTheLockedRow() => NoTrackingContext_SavesTheChangeToTheLockedRowCore();

    [SqlServerFact]
    public Task TrackedWithABinaryKey_IsRefreshedFromTheDatabase() => TrackedWithABinaryKey_IsRefreshedFromTheDatabaseCore();

    [SqlServerFact]
    public Task TrackedWithPendingChanges_Throws() => TrackedWithPendingChanges_ThrowsCore();
}
