using AppEngine.EFCore.Options;
using AppEngine.EFCore.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AppEngine.EFCore.Repositories.Tests;

public class RepositoryTests : IDisposable
{
    private readonly TestDatabase db = new(withInterceptors: false);

    public void Dispose() => db.Dispose();

    private static Repository<Tag, int, TestDbContext> Repo(TestDbContext context, SortMap<Tag>? sortMap = null)
        => new(context, sortMap ?? new SortMap<Tag>(), Microsoft.Extensions.Options.Options.Create(new PagingOptions()));

    private static SortMap<Tag> ByLabel() => new SortMap<Tag>().Add("label", t => t.Label);

    private async Task SeedAsync(params string[] labels)
    {
        await using var context = db.CreateContext();

        foreach (var label in labels)
        {
            context.Tags.Add(new Tag { Label = label });
            await context.SaveChangesAsync();
        }
    }

    private Task SeedAsync(int count) => SeedAsync([.. Enumerable.Range(1, count).Select(i => $"tag-{i}")]);

    private async Task<List<string>> LabelsAsync()
    {
        await using var context = db.CreateContext();

        return await context.Tags.OrderBy(t => t.Id).Select(t => t.Label).ToListAsync();
    }

    [Fact]
    public async Task Writes_AreNeverSavedByTheRepository()
    {
        await SeedAsync("a", "b");
        await using var context = db.CreateContext();
        var repo = Repo(context);
        var first = (await repo.GetByIdAsync(1))!;

        first.Label = "changed";
        repo.Update(first);
        repo.Add(new Tag { Label = "c" });
        repo.AddRange([new Tag { Label = "d" }]);
        Assert.True(await repo.RemoveByIdAsync(2));

        Assert.Equal(["a", "b"], await LabelsAsync());
        await context.SaveChangesAsync();
        Assert.Equal(["changed", "c", "d"], await LabelsAsync());
    }

    [Fact]
    public async Task Delete_And_Range_Methods_ApplyOnSave()
    {
        await SeedAsync(4);
        await using var context = db.CreateContext();
        var repo = Repo(context);
        var all = await context.Tags.OrderBy(t => t.Id).ToListAsync();

        all[0].Label = "x";
        all[1].Label = "y";
        repo.UpdateRange(all.Take(2));
        repo.Delete(all[2]);
        repo.DeleteRange([all[3]]);
        await context.SaveChangesAsync();

        Assert.Equal(["x", "y"], await LabelsAsync());
    }

    [Fact]
    public async Task RemoveByIdAsync_Missing_ReturnsFalse()
    {
        await using var context = db.CreateContext();

        Assert.False(await Repo(context).RemoveByIdAsync(999));
    }

    [Fact]
    public async Task Reads_GetByIdExistsCountAndAll()
    {
        await SeedAsync(2);
        await using var context = db.CreateContext();
        var repo = Repo(context);

        Assert.True(await repo.ExistsAsync(1));
        Assert.False(await repo.ExistsAsync(42));
        Assert.Empty(context.ChangeTracker.Entries());
        Assert.Equal(2, await repo.CountAsync());
        Assert.Equal(2, (await repo.GetAllAsync()).Count);
        Assert.Empty(context.ChangeTracker.Entries());
        Assert.Equal("tag-1", (await repo.GetByIdAsync(1))!.Label);
        Assert.Null(await repo.GetByIdAsync(999));
    }

    [Theory]
    [InlineData(1, 10, 10, true)]
    [InlineData(3, 10, 5, false)]
    [InlineData(10, 10, 0, false)]
    public async Task GetPagedAsync_ReturnsThePageAndItsMetadata(int pageNumber, int pageSize, int items, bool hasNext)
    {
        await SeedAsync(25);
        await using var context = db.CreateContext();

        var page = await Repo(context).GetPagedAsync(pageNumber, pageSize);

        Assert.Equal(items, page.Items!.Count());
        Assert.Equal(pageNumber - 1, page.PageIndex);
        Assert.Equal(25, page.TotalCount);
        Assert.Equal(hasNext, page.HasNextPage);
    }

    [Theory]
    [InlineData(null, false, "b,c,a")]
    [InlineData(null, true, "a,c,b")]
    [InlineData("label", false, "a,b,c")]
    [InlineData("LABEL", true, "c,b,a")]
    public async Task GetPagedAsync_OrdersByAllowedNameOrDefault(string? sortBy, bool descending, string expected)
    {
        await SeedAsync("b", "c", "a");
        await using var context = db.CreateContext();
        var sortMap = new SortMap<Tag>().Add("id", t => t.Id).Add("label", t => t.Label);

        var page = await Repo(context, sortMap).GetPagedAsync(1, 10, sortBy, descending);

        Assert.Equal(expected, string.Join(',', page.Items!.Select(t => t.Label)));
    }

    [Fact]
    public async Task GetPagedAsync_WithoutSortMap_OrdersByKey()
    {
        await SeedAsync("b", "a");
        await using var context = db.CreateContext();

        var page = await Repo(context).GetPagedAsync(1, 10, descending: true);

        Assert.Equal(["a", "b"], page.Items!.Select(t => t.Label));
    }

    [Fact]
    public async Task GetPagedAsync_EqualValues_AreSplitAcrossPagesByKey()
    {
        await SeedAsync("same", "same", "same");
        await using var context = db.CreateContext();
        var repo = Repo(context, ByLabel());

        var ids = new List<int>();

        for (var page = 1; page <= 3; page++)
        {
            ids.AddRange((await repo.GetPagedAsync(page, 1, "label")).Items!.Select(t => t.Id));
        }

        Assert.Equal([1, 2, 3], ids);
    }

    [Theory]
    [InlineData("password")]
    [InlineData("Id")]
    [InlineData("label; DROP TABLE Tags;--")]
    [InlineData("label desc")]
    [InlineData("Label.Length")]
    public async Task GetPagedAsync_NameOutsideTheAllowList_IsRejected(string sortBy)
    {
        await using var context = db.CreateContext();

        var error = await Assert.ThrowsAsync<ArgumentException>(() => Repo(context, ByLabel()).GetPagedAsync(1, 10, sortBy));

        Assert.DoesNotContain("DROP", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(1, 0)]
    [InlineData(1, -5)]
    [InlineData(1, 101)]
    [InlineData(int.MaxValue, 100)]
    public async Task GetPagedAsync_OutsideTheLimits_Throws(int pageNumber, int pageSize)
    {
        await using var context = db.CreateContext();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => Repo(context).GetPagedAsync(pageNumber, pageSize));
    }

    [Theory]
    [InlineData("'; DROP TABLE Tags; --")]
    [InlineData("\" OR \"1\"=\"1")]
    [InlineData("<script>alert(1)</script>")]
    public async Task MaliciousStrings_AreStoredAsData(string payload)
    {
        await using (var context = db.CreateContext())
        {
            Repo(context).Add(new Tag { Label = payload });
            await context.SaveChangesAsync();
        }

        Assert.Equal([payload], await LabelsAsync());
    }
}
