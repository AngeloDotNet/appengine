using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AppEngine.Serialization.Tests;

/// <summary>
/// Test delle opzioni JSON HTTP registrate da <c>AddHttpJsonOptions</c>.
/// </summary>
public sealed class HttpJsonOptionsTests
{
    [Fact]
    public void AddHttpJsonOptions_DefaultValues_AreWrittenAndNullsOmitted()
    {
        using var provider = new ServiceCollection().AddHttpJsonOptions().BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;

        var json = JsonSerializer.Serialize(new { Count = 0, Active = false, Day = DayOfWeek.Sunday, Missing = (string?)null }, options);

        Assert.Equal("""{"count":0,"active":false,"day":"Sunday"}""", json);
    }

    [Fact]
    public void AddHttpJsonOptions_UnsetStructsWithoutValue_AreOmitted()
    {
        using var provider = new ServiceCollection().AddHttpJsonOptions().BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;

        var json = JsonSerializer.Serialize(new Unset(1, default), options);

        Assert.Equal("""{"id":1}""", json);
    }

    [Fact]
    public void AddHttpJsonOptions_UnsetImmutableArray_IsOmitted()
    {
        using var provider = new ServiceCollection().AddHttpJsonOptions().BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;

        var json = JsonSerializer.Serialize(new UnsetList(1, default), options);

        Assert.Equal("""{"id":1}""", json);
    }

    private sealed record Unset(int Id, JsonElement Extra);

    private sealed record UnsetList(int Id, System.Collections.Immutable.ImmutableArray<int> Items);
}
