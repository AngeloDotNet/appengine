using AppEngine.EFCore.DependencyInjection;
using AppEngine.EFCore.Interceptors;
using AppEngine.EFCore.Services.Interfaces;
using AppEngine.EFCore.Tests.TestSupport;
using AppEngine.EFCore.UoW;
using AppEngine.EFCore.UoW.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AppEngine.EFCore.Tests.DependencyInjection;

public class ServiceCollectionExtensionsTests
{
    private static ServiceCollection WithDbContext()
    {
        var services = new ServiceCollection();
        services.AddDbContext<TestDbContext>(o => o.UseSqlite("DataSource=:memory:"));
        return services;
    }

    [Fact]
    public void AddUnitOfWork_CalledTwice_RegistersOneScopedUnitOfWork()
    {
        var services = WithDbContext();
        services.AddUnitOfWork<TestDbContext>();
        services.AddUnitOfWork<TestDbContext>();

        var descriptor = Assert.Single(services, d => d.ServiceType == typeof(IUnitOfWork));
        Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
    }

    [Fact]
    public void AddInterceptors_RegistersInterceptorsAndCurrentUser()
    {
        var services = new ServiceCollection();
        services.AddHttpContextAccessor();
        services.AddInterceptors();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<AuditSaveChangesInterceptor>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<SoftDeleteInterceptor>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ICurrentUserService>());
    }
}
