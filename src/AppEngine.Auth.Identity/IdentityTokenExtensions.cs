namespace AppEngine.Auth.Identity;

/// <summary>
/// Provides extension methods to log in the users of ASP.NET Core Identity with a JWT.
/// </summary>
public static class IdentityTokenExtensions
{
    // OWASP Password Storage Cheat Sheet, PBKDF2-HMAC-SHA512 (letta il 2026-12-28)
    private const int PasswordIterations = 220_000;

    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers ASP.NET Core Identity with safe defaults and <see cref="IIdentityTokenService"/>. The defaults are:
        /// passwords of at least 12 characters without composition rules, lockout of 5 minutes after 5 wrong passwords
        /// and 220,000 iterations for the password hash. The application adds the stores on the returned builder and
        /// registers the JWT authentication with <c>AddSimpleAuthentication</c>.
        /// </summary>
        /// <typeparam name="TUser">The type of the users.</typeparam>
        /// <param name="configure">Optional action that changes the Identity options after the defaults.</param>
        /// <returns>The Identity builder, to add roles and stores.</returns>
        public IdentityBuilder AddTokenIdentity<TUser>(Action<IdentityOptions>? configure = null) where TUser : class, new()
        {
            ArgumentNullException.ThrowIfNull(services);

            services.AddAuthentication();
            services.Configure<PasswordHasherOptions>(options => options.IterationCount = PasswordIterations);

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

            services.TryAddSingleton<DummyPasswordHash<TUser>>();
            services.TryAddScoped<IIdentityTokenService, IdentityTokenService<TUser>>();

            return builder;
        }
    }
}
