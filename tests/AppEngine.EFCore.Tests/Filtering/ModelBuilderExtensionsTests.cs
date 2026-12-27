using AppEngine.EFCore.Filtering;
using AppEngine.EFCore.Tests.TestSupport;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AppEngine.EFCore.Tests.Filtering;

public class ModelBuilderExtensionsTests
{
    private sealed class FilteredContext(DbContextOptions<FilteredContext> options) : DbContext(options)
    {
        public DbSet<Product> Products => Set<Product>();

        public DbSet<Tag> Tags => Set<Tag>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            _ = modelBuilder.Entity<Product>();
            _ = modelBuilder.Entity<Tag>();
            modelBuilder.ApplySoftDeleteQueryFilter();
        }
    }

    [Fact]
    public async Task ApplySoftDeleteQueryFilter_HidesDeletedRows_UntilTheFilterIsIgnored()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        await using var context = new FilteredContext(new DbContextOptionsBuilder<FilteredContext>().UseSqlite(connection).Options);
        await context.Database.EnsureCreatedAsync();
        context.Products.AddRange(new Product { Name = "a" }, new Product { Name = "b", IsDeleted = true });
        context.Tags.Add(new Tag { Label = "t" });
        await context.SaveChangesAsync();

        Assert.Equal(["a"], await context.Products.Select(p => p.Name).ToListAsync());
        Assert.Equal(2, await context.Products.IgnoreQueryFilters([ModelBuilderExtensions.SoftDeleteFilterName]).CountAsync());
        Assert.Equal(1, await context.Tags.CountAsync());
    }
}
