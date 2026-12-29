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

    [Fact]
    public void AddInterceptors_Alone_ResolvesTheCurrentUserService()
    {
        var services = new ServiceCollection();
        services.AddInterceptors();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.IsType<CurrentUserService>(scope.ServiceProvider.GetRequiredService<ICurrentUserService>());
    }

    [Fact]
    public void AddInterceptors_KeepsTheCurrentUserServiceOfTheApplication()
    {
        var services = new ServiceCollection();
        services.AddScoped<ICurrentUserService>(_ => new FakeCurrentUser("app-user"));
        services.AddInterceptors();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.Equal("app-user", scope.ServiceProvider.GetRequiredService<ICurrentUserService>().UserName);
    }
}
