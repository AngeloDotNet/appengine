using AppEngine.EFCore.Interceptors;
using AppEngine.EFCore.Options;
using AppEngine.EFCore.Services;
using AppEngine.EFCore.Services.Interfaces;
using AppEngine.EFCore.UoW;
using AppEngine.EFCore.UoW.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace AppEngine.EFCore.DependencyInjection;

/// <summary>
/// Provides extension methods to register the persistence services and to apply database migrations.
/// </summary>
public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the unit of work of the database context.
        /// </summary>
        /// <returns>The service collection, to allow chaining.</returns>
        public IServiceCollection AddUnitOfWork<TDbContext>() where TDbContext : DbContext
        {
            services.TryAddScoped<IUnitOfWork, UnitOfWork<TDbContext>>();

            return services;
        }

        /// <summary>
        /// Configures the limits of paged queries; they are validated when the application starts.
        /// Without this call the defaults of <see cref="PagingOptions"/> apply.
        /// </summary>
        /// <param name="configure">Changes the default limits.</param>
        /// <returns>The service collection, to allow chaining.</returns>
        public IServiceCollection AddPaging(Action<PagingOptions>? configure = null)
        {
            services.AddOptions<PagingOptions>()
                .Configure(options => configure?.Invoke(options))
                .Validate(options => options.DefaultPageSize >= 1 && options.DefaultPageSize <= options.MaxPageSize,
                    "DefaultPageSize must be between 1 and MaxPageSize.")
                .ValidateOnStart();

            return services;
        }

        /// <summary>
        /// Registers the audit and soft delete interceptors, the current user service and, when missing, the system <see cref="TimeProvider"/>.
        /// </summary>
        /// <returns>The service collection, to allow chaining.</returns>
        public IServiceCollection AddInterceptors()
        {
            services.TryAddSingleton(TimeProvider.System);
            services.AddScoped<AuditSaveChangesInterceptor>();
            services.AddScoped<SoftDeleteInterceptor>();

            services.AddScoped<ICurrentUserService, CurrentUserService>();

            return services;
        }
    }

    extension(IHost app)
    {
        /// <summary>
        /// Applies the pending migrations of the database context, using a new service scope.
        /// </summary>
        public void ApplyMigrations<TDbContext>() where TDbContext : DbContext
        {
            using var scope = app.Services.CreateScope();

            var dbContext = scope.ServiceProvider.GetRequiredService<TDbContext>();
            dbContext.Database.Migrate();
        }
    }
}