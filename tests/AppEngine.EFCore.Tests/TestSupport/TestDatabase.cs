using AppEngine.EFCore.Interceptors;
using AppEngine.EFCore.Services.Interfaces;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AppEngine.EFCore.Tests.TestSupport;

public sealed class FakeCurrentUser(string? userName) : ICurrentUserService
{
    public string? UserName { get; set; } = userName;

    public string? UserId => UserName;

    public bool IsAuthenticated => UserName is not null;
}

/// <summary>Clock that returns a different instant at every read, to detect values taken at different moments.</summary>
public sealed class TickingTimeProvider(DateTimeOffset start) : TimeProvider
{
    private int reads;

    public override DateTimeOffset GetUtcNow() => start.AddSeconds(Interlocked.Increment(ref reads));
}

/// <summary>SQLite in-memory database kept alive by an open connection.</summary>
public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection connection = new("DataSource=:memory:");

    public FakeCurrentUser User { get; }

    public DbContextOptions<TestDbContext> Options { get; }

    public TestDatabase(string? userName = "tester", bool withInterceptors = true, bool softDeleteFirst = false, TimeProvider? timeProvider = null)
    {
        connection.Open();
        User = new FakeCurrentUser(userName);

        var builder = new DbContextOptionsBuilder<TestDbContext>().UseSqlite(connection);
        if (withInterceptors)
        {
            var audit = new AuditSaveChangesInterceptor(User, timeProvider);
            var softDelete = new SoftDeleteInterceptor(User, timeProvider);
            builder.AddInterceptors(softDeleteFirst ? [softDelete, audit] : [audit, softDelete]);
        }

        Options = builder.Options;

        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    public TestDbContext CreateContext() => new(Options);

    public void Dispose() => connection.Dispose();
}
