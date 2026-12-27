using AppEngine.EFCore.DependencyInjection;
using AppEngine.EFCore.Interceptors;
using AppEngine.EFCore.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace AppEngine.EFCore.Tests.DependencyInjection;

public class ServiceCollectionExtensionsTests
{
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
