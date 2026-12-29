namespace AppEngine.Routing;

/// <summary>
/// Provides extension methods to discover and map endpoints that implement <see cref="IEndpointRouteHandlerBuilder"/>.
/// </summary>
public static class IEndpointRouteBuilderExtensions
{
    extension(IEndpointRouteBuilder endpoints)
    {
        /// <summary>
        /// Maps the endpoints defined in the calling assembly.
        /// </summary>
        /// <param name="predicate">Optional filter applied to the candidate types.</param>
        public void MapEndpoints(Func<Type, bool>? predicate = null) => MapEndpoints(endpoints, Assembly.GetCallingAssembly(), predicate);

        /// <summary>
        /// Maps the endpoints defined in the given assembly.
        /// </summary>
        /// <param name="assembly">The assembly to scan for <see cref="IEndpointRouteHandlerBuilder"/> implementations.</param>
        /// <param name="predicate">Optional filter applied to the candidate types.</param>
        public void MapEndpoints(Assembly assembly, Func<Type, bool>? predicate = null)
        {
            ArgumentNullException.ThrowIfNull(endpoints);
            ArgumentNullException.ThrowIfNull(assembly);

            var endpointRouteHandlerBuilderInterfaceType = typeof(IEndpointRouteHandlerBuilder);

            var endpointRouteHandlerBuilderTypes = assembly.GetTypes().Where(t
                => t.IsClass && !t.IsAbstract && !t.IsGenericType && endpointRouteHandlerBuilderInterfaceType.IsAssignableFrom(t)
                    && (predicate?.Invoke(t) ?? true));

            // Il metodo pubblico del tipo ha la precedenza, anche se dichiarato con new. Un'implementazione esplicita
            // non ne ha uno: in quel caso la chiamata passa dall'interfaccia
            var mapMethod = typeof(IEndpointRouteBuilderExtensions).GetMethod(nameof(Map), BindingFlags.NonPublic | BindingFlags.Static)!;

            foreach (var endpointRouteHandlerBuilderType in endpointRouteHandlerBuilderTypes)
            {
                var publicMethod = endpointRouteHandlerBuilderType.GetMethod(nameof(IEndpointRouteHandlerBuilder.MapEndpoints),
                    BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy, [typeof(IEndpointRouteBuilder)]);

                (publicMethod ?? mapMethod.MakeGenericMethod(endpointRouteHandlerBuilderType)).Invoke(null, [endpoints]);
            }
        }

        /// <summary>
        /// Maps the endpoints defined in the assembly that contains the given type.
        /// </summary>
        /// <param name="predicate">Optional filter applied to the candidate types.</param>
        public void MapEndpointsFromAssemblyContaining<T>(Func<Type, bool>? predicate = null) where T : class
            => MapEndpoints(endpoints, typeof(T).Assembly, predicate);

        /// <summary>
        /// Maps the endpoints of a single <see cref="IEndpointRouteHandlerBuilder"/> implementation.
        /// </summary>
        public void MapEndpoints<T>() where T : IEndpointRouteHandlerBuilder => T.MapEndpoints(endpoints);
    }

    private static void Map<T>(IEndpointRouteBuilder endpoints) where T : IEndpointRouteHandlerBuilder => T.MapEndpoints(endpoints);
}