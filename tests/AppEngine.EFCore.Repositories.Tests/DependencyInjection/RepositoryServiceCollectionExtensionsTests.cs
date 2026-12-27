using AppEngine.EFCore.Repositories.DependencyInjection;
using AppEngine.EFCore.Repositories.Interfaces;
using AppEngine.EFCore.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AppEngine.EFCore.Repositories.Tests.DependencyInjection;

public class RepositoryServiceCollectionExtensionsTests
{
    [Fact]
    public void AddPersistence_CalledTwice_RegistersOneScopedRepository()
    {
        var services = new ServiceCollection();
        services.AddDbContext<TestDbContext>(o => o.UseSqlite("DataSource=:memory:"));

        services.AddPersistence<Tag, int, TestDbContext>(sort => sort.Add("label", t => t.Label));
        services.AddPersistence<Tag, int, TestDbContext>();

        var descriptor = Assert.Single(services, d => d.ServiceType == typeof(IRepository<Tag, int>));
        Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        Assert.IsType<Repository<Tag, int, TestDbContext>>(scope.ServiceProvider.GetRequiredService<IRepository<Tag, int>>());
    }

    [Theory]
    [InlineData("")]
    [InlineData("label")]
    public void SortMap_InvalidOrRepeatedName_Throws(string name)
    {
        var sortMap = new SortMap<Tag>().Add("label", t => t.Label);

        Assert.ThrowsAny<ArgumentException>(() => sortMap.Add(name, t => t.Id));
    }
}
