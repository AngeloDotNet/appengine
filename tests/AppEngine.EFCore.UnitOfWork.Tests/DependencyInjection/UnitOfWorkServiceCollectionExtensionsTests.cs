using AppEngine.EFCore.Tests.TestSupport;
using AppEngine.EFCore.UnitOfWork.DependencyInjection;
using AppEngine.EFCore.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AppEngine.EFCore.UnitOfWork.Tests.DependencyInjection;

public class UnitOfWorkServiceCollectionExtensionsTests
{
    private sealed class OtherContext(DbContextOptions<OtherContext> options) : DbContext(options);

    [Fact]
    public void AddUnitOfWork_CalledTwiceForTheSameContext_RegistersOneScopedUnitOfWork()
    {
        var services = new ServiceCollection();
        services.AddDbContext<TestDbContext>(o => o.UseSqlite("DataSource=:memory:"));

        services.AddUnitOfWork<TestDbContext>();
        services.AddUnitOfWork<TestDbContext>();

        var descriptor = Assert.Single(services, d => d.ServiceType == typeof(IUnitOfWork));
        Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        Assert.IsType<UnitOfWork<TestDbContext>>(scope.ServiceProvider.GetRequiredService<IUnitOfWork>());
    }

    [Fact]
    public void AddUnitOfWork_ForASecondContext_Throws()
    {
        var services = new ServiceCollection();
        services.AddUnitOfWork<TestDbContext>();

        Assert.Throws<InvalidOperationException>(() => services.AddUnitOfWork<OtherContext>());
    }
}
