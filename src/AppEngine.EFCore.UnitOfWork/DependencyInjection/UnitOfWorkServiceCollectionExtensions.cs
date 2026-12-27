using AppEngine.EFCore.UnitOfWork.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AppEngine.EFCore.UnitOfWork.DependencyInjection;

/// <summary>
/// Provides extension methods to register the unit of work.
/// </summary>
public static class UnitOfWorkServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the unit of work of the database context. Repeating the call for the same context has no effect.
        /// </summary>
        /// <returns>The service collection, to allow chaining.</returns>
        /// <exception cref="InvalidOperationException">The unit of work of another database context is already registered.</exception>
        public IServiceCollection AddUnitOfWork<TDbContext>() where TDbContext : DbContext
        {
            var registered = services.FirstOrDefault(d => d.ServiceType == typeof(IUnitOfWork) && !d.IsKeyedService)?.ImplementationType;

            // Con due contesti il secondo non verrebbe mai salvato: meglio fermarsi all'avvio
            if (registered is { IsGenericType: true } && registered.GetGenericTypeDefinition() == typeof(UnitOfWork<>)
                && registered != typeof(UnitOfWork<TDbContext>))
            {
                throw new InvalidOperationException(
                    $"IUnitOfWork is already registered for {registered.GenericTypeArguments[0].Name}: it cannot also serve {typeof(TDbContext).Name}.");
            }

            services.TryAddScoped<IUnitOfWork, UnitOfWork<TDbContext>>();

            return services;
        }
    }
}
