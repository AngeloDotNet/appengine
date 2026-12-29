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
        /// Registers what a multi-tenant context needs: the tenant resolved from a claim of the authenticated user and the
        /// <see cref="TenantSaveChangesInterceptor{TTenantId}"/>. An <see cref="ICurrentTenant{TTenantId}"/> already registered by the application is kept.
        /// The context still has to implement <see cref="ITenantContext{TTenantId}"/>, call <c>ApplyTenantQueryFilter</c> and add the interceptor.
        /// </summary>
        /// <typeparam name="TTenantId">The tenant identifier type.</typeparam>
        /// <param name="configure">Changes the default options.</param>
        /// <returns>The service collection, to allow chaining.</returns>
        public IServiceCollection AddMultiTenancy<TTenantId>(Action<TenantOptions>? configure = null)
            where TTenantId : IEquatable<TTenantId>, IParsable<TTenantId>
        {
            services.AddOptions<TenantOptions>()
                .Configure(options => configure?.Invoke(options))
                .Validate(options => !string.IsNullOrWhiteSpace(options.ClaimType), "ClaimType must not be empty.")
                .ValidateOnStart();

            services.AddHttpContextAccessor();
            services.TryAddScoped<ICurrentTenant<TTenantId>, ClaimsCurrentTenant<TTenantId>>();
            services.TryAddSingleton<TenantSaveChangesInterceptor<TTenantId>>();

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