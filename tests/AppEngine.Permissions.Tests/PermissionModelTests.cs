namespace AppEngine.Permissions.Tests;

public sealed class PermissionModelTests : IAsyncLifetime
{
    private readonly SqliteConnection connection = new("DataSource=:memory:");

    public async Task InitializeAsync()
    {
        await connection.OpenAsync();
        await using var context = NewContext();
        await context.Database.EnsureCreatedAsync();
        context.Add(new PermissionDefinition { Code = "orders.delete" });
        await context.SaveChangesAsync();
    }

    public async Task DisposeAsync() => await connection.DisposeAsync();

    private TestContext NewContext() => new(new DbContextOptionsBuilder<TestContext>().UseSqlite(connection).Options);

    private async Task SaveAsync(params object[] entities)
    {
        await using var context = NewContext();
        context.AddRange(entities);
        await context.SaveChangesAsync();
    }

    [Fact]
    public void The_tables_have_the_default_names()
    {
        using var context = NewContext();

        Assert.Equal("Permissions", context.Model.FindEntityType(typeof(PermissionDefinition))!.GetTableName());
        Assert.Equal("RolePermissions", context.Model.FindEntityType(typeof(RoleAssignment))!.GetTableName());
        Assert.Equal("UserPermissions", context.Model.FindEntityType(typeof(UserAssignment))!.GetTableName());
    }

    [Fact]
    public void Names_and_schema_can_be_changed()
    {
        using var context = new RenamedContext(new DbContextOptionsBuilder<RenamedContext>().UseSqlite(connection).Options);

        var entity = context.Model.FindEntityType(typeof(UserAssignment))!;

        Assert.Equal("AclUsers", entity.GetTableName());
        Assert.Equal("security", entity.GetSchema());
    }

    [Fact]
    public async Task The_same_permission_is_assigned_once_per_subject_and_tenant()
    {
        await SaveAsync(
            new RoleAssignment { RoleName = "sales", PermissionCode = "orders.delete" },
            new RoleAssignment { RoleName = "sales", PermissionCode = "orders.delete", TenantId = "a" },
            new UserAssignment { UserId = "anna", PermissionCode = "orders.delete", IsGranted = false });

        await Assert.ThrowsAsync<DbUpdateException>(
            () => SaveAsync(new RoleAssignment { RoleName = "sales", PermissionCode = "orders.delete" }));
        await Assert.ThrowsAsync<DbUpdateException>(
            () => SaveAsync(new UserAssignment { UserId = "anna", PermissionCode = "orders.delete", IsGranted = true }));
    }

    [Fact]
    public async Task An_assignment_needs_an_existing_permission()
    {
        await Assert.ThrowsAsync<DbUpdateException>(
            () => SaveAsync(new RoleAssignment { RoleName = "sales", PermissionCode = "missing" }));
        await Assert.ThrowsAsync<DbUpdateException>(
            () => SaveAsync(new UserAssignment { UserId = "anna", PermissionCode = "missing", IsGranted = true }));
    }

    [Fact]
    public async Task Deleting_a_permission_deletes_its_assignments()
    {
        await SaveAsync(
            new RoleAssignment { RoleName = "sales", PermissionCode = "orders.delete" },
            new UserAssignment { UserId = "anna", PermissionCode = "orders.delete", IsGranted = true });

        await using var context = NewContext();
        await context.Set<PermissionDefinition>().Where(permission => permission.Code == "orders.delete").ExecuteDeleteAsync();

        Assert.Empty(await context.Set<RoleAssignment>().ToListAsync());
        Assert.Empty(await context.Set<UserAssignment>().ToListAsync());
    }

    private sealed class TestContext(DbContextOptions<TestContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.AddPermissions();
    }

    private sealed class RenamedContext(DbContextOptions<RenamedContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.AddPermissions(tables =>
        {
            tables.Schema = "security";
            tables.UserPermissionsTable = "AclUsers";
        });
    }
}
