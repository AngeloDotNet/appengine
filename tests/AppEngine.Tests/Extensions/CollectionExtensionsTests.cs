namespace AppEngine.Tests.Extensions;

public class CollectionExtensionsTests
{
    private static async IAsyncEnumerable<int> AsyncRange(int count, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        for (var i = 0; i < count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Yield();
            yield return i;
        }
    }

    [Fact]
    public void LinqOperators_AreNotAmbiguous_WithEngineNamespaceImported()
    {
        // Con i doppioni nell'engine queste chiamate non compilano (CS0121)
        IEnumerable<string> source = ["a", "A", "b"];

        var distinct = source.DistinctBy(s => s, StringComparer.OrdinalIgnoreCase);
        var chunks = source.Chunk(2).ToList();

        Assert.Equal(["a", "b"], distinct);
        Assert.Equal(2, chunks.Count);
    }

    [Fact]
    public void ForEach_InvokesActionAndReturnsSource()
    {
        var seen = new List<int>();
        int[] source = [1, 2, 3];

        var returned = source.ForEach(seen.Add);

        Assert.Equal([1, 2, 3], seen);
        Assert.Same(source, returned);
    }

    private sealed class Box
    {
        public int Value { get; set; }
    }

    [Fact]
    public void ForEach_DeferredSequence_KeepsTheChanges()
    {
        var boxes = new[] { 1 }.Select(_ => new Box()).ForEach(b => b.Value = 1).ToList();

        Assert.Equal(1, Assert.Single(boxes).Value);
    }

    [Fact]
    public async Task ForEachAsync_DeferredSequence_KeepsTheChanges()
    {
        var result = await Enumerable.Range(0, 2).Select(_ => new Box()).ForEachAsync(b =>
        {
            b.Value = 1;
            return Task.CompletedTask;
        });

        Assert.Equal([1, 1], result.Select(b => b.Value));
    }

    [Fact]
    public async Task ForEachAsync_EndlessSequence_StopsOnCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        var read = 0;

        // Il limite evita che il test resti appeso se la sequenza venisse letta tutta in anticipo
        IEnumerable<int> Poll()
        {
            while (read < 1000)
            {
                yield return ++read;
            }
        }

        await Assert.ThrowsAsync<OperationCanceledException>(() => Poll().ForEachAsync(_ =>
        {
            cancellation.Cancel();
            return Task.CompletedTask;
        }, cancellation.Token));

        Assert.Equal(2, read);
    }

    [Fact]
    public void ForEach_QueueIsReturnedAsIs()
    {
        var source = new Queue<int>([1, 2]);

        Assert.Same(source, source.ForEach(_ => { }));
    }

    [Fact]
    public async Task ForEachAsync_RunsSequentially()
    {
        var seen = new List<int>();

        await new[] { 1, 2, 3 }.ForEachAsync(async i =>
        {
            await Task.Yield();
            seen.Add(i);
        });

        Assert.Equal([1, 2, 3], seen);
    }

    [Fact]
    public async Task ForEachAsync_CancelledToken_Throws()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            new[] { 1 }.ForEachAsync(_ => Task.CompletedTask, cts.Token));
    }

    [Fact]
    public async Task SelectAsync_ProjectsInOrder()
    {
        var result = await new[] { 1, 2, 3 }.SelectAsync(async i =>
        {
            await Task.Yield();
            return i * 10;
        });

        Assert.Equal([10, 20, 30], result);
    }

    [Fact]
    public async Task SelectAsync_CancelledToken_Throws()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            new[] { 1 }.SelectAsync(i => Task.FromResult(i), cts.Token));
    }

    [Fact]
    public void IsEmpty_IsNotEmpty()
    {
        Assert.True(Array.Empty<int>().IsEmpty());
        Assert.False(Array.Empty<int>().IsNotEmpty());
        Assert.False(new[] { 1 }.IsEmpty());
        Assert.True(new[] { 1 }.IsNotEmpty());
    }

    [Fact]
    public void WhereIf_Enumerable_FiltersOnlyWhenConditionTrue()
    {
        int[] source = [1, 2, 3, 4];

        Assert.Equal([2, 4], source.WhereIf(true, i => i % 2 == 0));
        Assert.Equal(source, source.WhereIf(false, i => i % 2 == 0));
    }

    [Fact]
    public void WhereIf_Queryable_FiltersOnlyWhenConditionTrue()
    {
        var source = new[] { 1, 2, 3, 4 }.AsQueryable();

        Assert.Equal([2, 4], source.WhereIf(true, i => i % 2 == 0));
        Assert.Equal(4, source.WhereIf(false, i => i % 2 == 0).Count());
    }

    [Fact]
    public void EmptyIfNull_Enumerable()
    {
        IEnumerable<int>? nothing = null;
        int[] values = [1];

        Assert.Empty(nothing.EmptyIfNull());
        Assert.Same(values, values.EmptyIfNull());
    }

    [Fact]
    public void EmptyIfNull_Queryable()
    {
        IQueryable<int>? nothing = null;
        var values = new[] { 1 }.AsQueryable();

        Assert.Empty(nothing.EmptyIfNull());
        Assert.Same(values, values.EmptyIfNull());
    }

    [Fact]
    public async Task ToListAsync_MaterializesAsyncSequence()
    {
        var result = await AppCollection.ToListAsync(AsyncRange(3));

        Assert.Equal([0, 1, 2], result);
    }

    [Fact]
    public async Task ToListAsync_CancelledToken_Throws()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await AppCollection.ToListAsync(AsyncRange(3), cts.Token));
    }

    [Fact]
    public void Remove_ByPredicate_RemovesAllMatches_List()
    {
        var list = new List<int> { 1, 2, 3, 4, 5, 6 };

        AppCollection.Remove(list, i => i % 2 == 0);

        Assert.Equal([1, 3, 5], list);
    }

    [Fact]
    public void Remove_ByPredicate_WorksOnHashSet()
    {
        ICollection<int> set = new HashSet<int> { 1, 2, 3, 4 };

        AppCollection.Remove(set, i => i > 2);

        Assert.Equal([1, 2], set.Order());
    }

    [Fact]
    public void Remove_ByPredicate_NoMatch_LeavesCollection()
    {
        var list = new List<int> { 1, 2 };

        AppCollection.Remove(list, i => i > 10);

        Assert.Equal([1, 2], list);
    }

    [Fact]
    public void NullOrEmptyHelpers()
    {
        IEnumerable<int>? nothing = null;

        Assert.True(nothing.IsNullOrEmpty());
        Assert.True(Array.Empty<int>().IsNullOrEmpty());
        Assert.False(new[] { 1 }.IsNullOrEmpty());

        Assert.False(nothing.IsNotNullOrEmpty());
        Assert.True(new[] { 1 }.IsNotNullOrEmpty());

        Assert.False(nothing.HasItems());
        Assert.True(new[] { 1 }.HasItems());
    }

    [Fact]
    public void GetCount_And_GetLongCount()
    {
        IEnumerable<int>? nothing = null;
        int[] values = [1, 2, 3, 4];

        Assert.Equal(0, nothing.GetCount());
        Assert.Equal(4, values.GetCount());
        Assert.Equal(2, values.GetCount(i => i > 2));

        Assert.Equal(0L, nothing.GetLongCount());
        Assert.Equal(4L, values.GetLongCount());
        Assert.Equal(3L, values.GetLongCount(i => i > 1));
    }

    [Fact]
    public void Remove_ByPredicate_EqualElements_RemovesTheMatchingInstance()
    {
        var keep = new Tag("a");
        var drop = new Tag("a");
        var list = new List<Tag> { keep, drop };

        AppCollection.Remove(list, tag => ReferenceEquals(tag, drop));

        Assert.Same(keep, Assert.Single(list));
    }

    [Fact]
    public void NullArguments_ThrowArgumentNullException()
    {
        List<int> missing = null!;

        Assert.Throws<ArgumentNullException>(() => AppCollection.Remove(missing, i => i > 0));
        Assert.Throws<ArgumentNullException>(() => AppCollection.Remove(new List<int>(), null!));
        Assert.Throws<ArgumentNullException>(() => missing.ForEach<int>(_ => { }));
        Assert.Throws<ArgumentNullException>(() => new[] { 1 }.ForEach<int>(null!));
    }

    private sealed record Tag(string Name);
}
