using AppEngine.EFCore.DependencyInjection;
using AppEngine.EFCore.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AppEngine.EFCore.Tests.Options;

public class PagingOptionsTests
{
    [Fact]
    public void Defaults_Are20And100()
    {
        var options = new PagingOptions();

        Assert.Equal((20, 100), (options.DefaultPageSize, options.MaxPageSize));
    }

    [Theory]
    [InlineData(0, 100)]
    [InlineData(200, 100)]
    public void AddPaging_InconsistentLimits_FailValidation(int defaultSize, int maxSize)
    {
        var services = new ServiceCollection();
        services.AddPaging(o => (o.DefaultPageSize, o.MaxPageSize) = (defaultSize, maxSize));
        using var provider = services.BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<PagingOptions>>().Value);
    }
}
