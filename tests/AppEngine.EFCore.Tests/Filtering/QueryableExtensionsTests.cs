using AppEngine.EFCore.Filtering;
using AppEngine.EFCore.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace AppEngine.EFCore.Tests.Filtering;

public class QueryableExtensionsTests : IDisposable
{
    private readonly TestDatabase db = new(withInterceptors: false);

    public void Dispose() => db.Dispose();

    [Fact]
    public async Task WhereActive_ExcludesDeletedRows()
    {
        await using var context = db.CreateContext();
        context.Products.AddRange(new Product { Name = "a" }, new Product { Name = "b", IsDeleted = true });
        await context.SaveChangesAsync();

        Assert.Equal(["a"], await context.Products.WhereActive().Select(p => p.Name).ToListAsync());
    }

    [Theory]
    [InlineData("acme", 1)]
    [InlineData("other", 1)]
    [InlineData("ACME' OR '1'='1", 0)]
    [InlineData("", 0)]
    public async Task ForTenant_ReturnsOnlyRowsOfThatTenant(string tenantId, int expected)
    {
        await using var context = db.CreateContext();
        context.Documents.AddRange(new Document { TenantId = "acme" }, new Document { TenantId = "other" });
        await context.SaveChangesAsync();

        Assert.Equal(expected, await context.Documents.ForTenant(tenantId).CountAsync());
    }

    [Fact]
    public async Task ForTenant_Null_Throws()
    {
        await using var context = db.CreateContext();

        Assert.Throws<ArgumentNullException>(() => context.Documents.ForTenant((string)null!));
    }
}
