using AppEngine.EFCore.Entities.Interfaces;
using AppEngine.EFCore.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AppEngine.EFCore.Repositories.DependencyInjection;

/// <summary>
/// Provides extension methods to register the generic repository.
/// </summary>
public static class RepositoryServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the generic repository of an entity with its allow-list of orderings. A later call for the same entity is ignored.
        /// </summary>
        /// <param name="configureSort">Registers the allowed orderings; without any, pages are ordered by key.</param>
        /// <returns>The service collection, to allow chaining.</returns>
        public IServiceCollection AddPersistence<TEntity, TKey, TDbContext>(Action<SortMap<TEntity>>? configureSort = null)
            where TEntity : class, IEntity<TKey>
            where TKey : IEquatable<TKey>
            where TDbContext : DbContext
        {
            var sortMap = new SortMap<TEntity>();
            configureSort?.Invoke(sortMap);

            services.AddOptions();
            services.TryAddSingleton(sortMap);
            services.TryAddScoped<IRepository<TEntity, TKey>, Repository<TEntity, TKey, TDbContext>>();

            return services;
        }
    }
}
