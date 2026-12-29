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
}
