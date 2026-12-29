namespace AppEngine.EFCore.DependencyInjection;

/// <summary>
/// Provides extension methods to register the persistence services and to apply database migrations.
/// </summary>
public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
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
        /// Registers an exception handler that turns a <see cref="DbUpdateConcurrencyException"/> into a <c>409</c> problem details response.
        /// Exception handlers run in registration order: call it before registering a catch-all one.
        /// The application must also call <c>UseExceptionHandler</c>.
        /// </summary>
        /// <returns>The service collection, to allow chaining.</returns>
        public IServiceCollection AddConcurrencyExceptionHandler()
        {
            services.AddProblemDetails();
            services.AddExceptionHandler<ConcurrencyExceptionHandler>();

            return services;
        }

        /// <summary>
        /// Registers the audit and soft delete interceptors, the HTTP context accessor and, when missing, the current user service and the system <see cref="TimeProvider"/>.
        /// An <see cref="ICurrentUserService"/> already registered by the application is kept.
        /// </summary>
        /// <returns>The service collection, to allow chaining.</returns>
        public IServiceCollection AddInterceptors()
        {
            services.TryAddSingleton(TimeProvider.System);
            services.AddScoped<AuditSaveChangesInterceptor>();
            services.AddScoped<SoftDeleteInterceptor>();

            services.AddHttpContextAccessor();
            services.TryAddScoped<ICurrentUserService, CurrentUserService>();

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