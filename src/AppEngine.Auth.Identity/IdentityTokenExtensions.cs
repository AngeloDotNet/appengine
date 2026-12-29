namespace AppEngine.Auth.Identity;

/// <summary>
/// Provides extension methods to log in the users of ASP.NET Core Identity with a JWT.
/// </summary>
public static class IdentityTokenExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers ASP.NET Core Identity with safe defaults and <see cref="IIdentityTokenService"/>. The defaults are:
        /// passwords of at least 12 characters without composition rules, lockout of 5 minutes after 5 wrong passwords
        /// and 220,000 iterations for the password hash. The application adds the stores on the returned builder and
        /// registers the JWT authentication with <c>AddSimpleAuthentication</c>. The application does not start with a
        /// password shorter than 12 characters, more than 5 attempts, a lockout shorter than 5 minutes or the lockout
        /// disabled for new users, nor with less than 220,000 iterations of the password hash.
        /// </summary>
        /// <typeparam name="TUser">The type of the users.</typeparam>
        /// <param name="configure">Optional action that changes the Identity options after the defaults.</param>
        /// <returns>The Identity builder, to add roles and stores.</returns>
        public IdentityBuilder AddTokenIdentity<TUser>(Action<IdentityOptions>? configure = null) where TUser : class, new()
        {
            ArgumentNullException.ThrowIfNull(services);

            services.AddAuthentication();
            services.Configure<PasswordHasherOptions>(options => options.IterationCount = PasswordHasherOptionsValidator.MinIterations);

            var builder = services.AddIdentityCore<TUser>(options =>
            {
                options.Password.RequiredLength = 12;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                configure?.Invoke(options);
            }).AddSignInManager();

            services.AddOptions<IdentityOptions>().ValidateOnStart();
            services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<IdentityOptions>, IdentityOptionsValidator>());
            services.AddOptions<PasswordHasherOptions>().ValidateOnStart();
            services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<PasswordHasherOptions>, PasswordHasherOptionsValidator>());
            services.TryAddSingleton<DummyPasswordHash<TUser>>();
            services.TryAddScoped<IIdentityTokenService, IdentityTokenService<TUser>>();

            return builder;
        }

        /// <summary>
        /// Registers ASP.NET Core Identity like <c>AddTokenIdentity</c> and reads the <see cref="IdentityOptions"/> from the
        /// given section of the configuration. A value of the section wins over the same value set in the code, and the
        /// same minimums apply.
        /// </summary>
        /// <typeparam name="TUser">The type of the users.</typeparam>
        /// <param name="configuration">The application configuration.</param>
        /// <param name="sectionName">The name of the section; without it the defaults remain.</param>
        /// <param name="configure">Optional action that changes the Identity options after the defaults.</param>
        /// <returns>The Identity builder, to add roles and stores.</returns>
        public IdentityBuilder AddTokenIdentity<TUser>(IConfiguration configuration, string sectionName = "Identity",
            Action<IdentityOptions>? configure = null) where TUser : class, new()
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);
            ArgumentException.ThrowIfNullOrWhiteSpace(sectionName);

            var builder = services.AddTokenIdentity<TUser>(configure);

            // PostConfigure: la configurazione vince anche sui Configure che l'applicazione aggiunge dopo
            services.PostConfigure<IdentityOptions>(options => configuration.GetSection(sectionName).Bind(options));

            return builder;
        }
    }
}
