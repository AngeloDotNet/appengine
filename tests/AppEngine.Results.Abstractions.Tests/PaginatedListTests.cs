using System.Text.Json;
using AppEngine.Results;

namespace AppEngine.Results.Abstractions.Tests;

public class PaginatedListTests
{
    [Theory]
    [InlineData(5, 1, 2, true)]
    [InlineData(4, 2, 2, false)]
    [InlineData(0, 1, 10, false)]
    [InlineData(int.MaxValue, int.MaxValue, int.MaxValue, false)]
    public void HasNextPage_counts_from_page_one(int totalCount, int pageNumber, int pageSize, bool expected)
        => Assert.Equal(expected, new PaginatedList<int>([], totalCount, pageNumber, pageSize).HasNextPage);

    [Theory]
    [InlineData(-1, 1, 1)]
    [InlineData(0, 0, 1)]
    [InlineData(0, 1, 0)]
    public void Values_out_of_range_are_rejected(int totalCount, int pageNumber, int pageSize)
        => Assert.Throws<ArgumentOutOfRangeException>(() => new PaginatedList<int>([], totalCount, pageNumber, pageSize));

    [Fact]
    public void Null_items_are_rejected()
        => Assert.Throws<ArgumentNullException>(() => new PaginatedList<int>(null!, 0, 1, 1));

    [Fact]
    public void A_page_survives_a_json_round_trip()
    {
        var json = JsonSerializer.Serialize(new PaginatedList<int>([1, 2], 3, 1, 2), JsonSerializerOptions.Web);

        var page = JsonSerializer.Deserialize<PaginatedList<int>>(json, JsonSerializerOptions.Web)!;

        Assert.Equal([1, 2], page.Items);
        Assert.Equal(1, page.PageNumber);
        Assert.True(page.HasNextPage);
    }
}
