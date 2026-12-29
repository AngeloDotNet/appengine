namespace AppEngine.Auth.Identity.Tests;

public sealed class IdentityTokenServiceTests
{
    private const string Password = "correct horse battery";

    private static ServiceProvider Build(string roleClaimType = ClaimTypes.Role, Action<IdentityOptions>? configure = null,
        IPasswordHasher<AppUser>? hasher = null)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:JwtBearer:SecurityKey"] = "identity-tests-key-of-at-least-32-bytes",
            ["Jwt:JwtBearer:Issuers:0"] = "tests",
            ["Jwt:JwtBearer:Audiences:0"] = "tests",
            ["Jwt:JwtBearer:ExpirationTime"] = "00:05:00",
            ["Jwt:JwtBearer:RoleClaimType"] = roleClaimType
        }).Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<InMemoryStore>();
        services.AddSimpleAuthentication(configuration, "Jwt");
        var identity = services.AddTokenIdentity<AppUser>(configure).AddRoles<AppRole>();
        identity.Services.AddSingleton<IUserStore<AppUser>>(provider => provider.GetRequiredService<InMemoryStore>());
        identity.Services.AddSingleton<IRoleStore<AppRole>>(provider => provider.GetRequiredService<InMemoryStore>());

        if (hasher is not null)
        {
            services.AddSingleton(hasher);
        }

        return services.BuildServiceProvider(validateScopes: true);
    }

    private static async Task<AppUser> CreateUserAsync(IServiceProvider services, Action<AppUser>? change = null)
    {
        var users = services.GetRequiredService<UserManager<AppUser>>();
        var user = new AppUser { UserName = "anna" };
        change?.Invoke(user);
        var result = await users.CreateAsync(user, Password);
        Assert.True(result.Succeeded, string.Join(" ", result.Errors.Select(error => error.Code)));

        return user;
    }

    private static Task<string?> LoginAsync(IServiceProvider services, string userName = "anna", string password = Password)
        => services.GetRequiredService<IIdentityTokenService>().CreateTokenAsync(userName, password);

    [Theory]
    [InlineData(ClaimTypes.Role)]
    [InlineData("role")]
    public async Task Valid_credentials_give_a_token_with_id_name_roles_and_claims(string roleClaimType)
    {
        await using var provider = Build(roleClaimType);
        await using var scope = provider.CreateAsyncScope();
        var user = await CreateUserAsync(scope.ServiceProvider, user =>
        {
            user.Roles.Add("admin");
            user.Claims.Add(new Claim("tenant_id", "tenant-a"));
        });

        var token = await LoginAsync(scope.ServiceProvider);

        var principal = await scope.ServiceProvider.GetRequiredService<IJwtBearerService>().ValidateTokenAsync(token!);
        Assert.Equal("anna", principal.Identity!.Name);
        Assert.True(principal.IsInRole("admin"));
        Assert.Equal("tenant-a", principal.FindFirst("tenant_id")!.Value);
        var readable = new Microsoft.IdentityModel.JsonWebTokens.JsonWebToken(token);
        Assert.Equal(user.Id, readable.Subject);
        Assert.DoesNotContain(readable.Claims, claim => claim.Value == user.SecurityStamp);
    }

    [Theory]
    [InlineData("anna", "wrong password here")]
    [InlineData("nobody", Password)]
    [InlineData("", Password)]
    [InlineData("anna", "")]
    [InlineData("anna' OR '1'='1", Password)]
    public async Task Wrong_credentials_give_no_token(string userName, string password)
    {
        await using var provider = Build();
        await using var scope = provider.CreateAsyncScope();
        await CreateUserAsync(scope.ServiceProvider);

        Assert.Null(await LoginAsync(scope.ServiceProvider, userName, password));
    }

    [Fact]
    public async Task Oversized_input_gives_no_token()
    {
        await using var provider = Build();
        await using var scope = provider.CreateAsyncScope();
        await CreateUserAsync(scope.ServiceProvider);

        Assert.Null(await LoginAsync(scope.ServiceProvider, new string('a', 300)));
        Assert.Null(await LoginAsync(scope.ServiceProvider, password: new string('a', 100_000)));
    }

    [Fact]
    public async Task After_five_wrong_passwords_the_right_one_is_refused()
    {
        await using var provider = Build();
        await using var scope = provider.CreateAsyncScope();
        await CreateUserAsync(scope.ServiceProvider);
        for (var i = 0; i < 5; i++)
        {
            await LoginAsync(scope.ServiceProvider, password: "wrong password here");
        }

        Assert.Null(await LoginAsync(scope.ServiceProvider));
    }

    // Due hash nello stesso tentativo lo farebbero durare il doppio, rivelando che l'utente esiste
    [Fact]
    public async Task Every_attempt_verifies_one_hash_also_while_the_lockout_starts()
    {
        var hasher = new CountingHasher();
        await using var provider = Build(hasher: hasher);
        await using var scope = provider.CreateAsyncScope();
        await CreateUserAsync(scope.ServiceProvider);

        for (var i = 1; i <= 7; i++)
        {
            await LoginAsync(scope.ServiceProvider, password: "wrong password here");

            Assert.Equal(i, hasher.Verifications);
        }
    }

    [Fact]
    public async Task A_user_with_a_second_factor_gets_no_token()
    {
        await using var provider = Build();
        await using var scope = provider.CreateAsyncScope();
        await CreateUserAsync(scope.ServiceProvider, user => user.TwoFactorEnabled = true);

        Assert.Null(await LoginAsync(scope.ServiceProvider));
    }

    [Fact]
    public async Task A_user_not_allowed_to_sign_in_gets_no_token()
    {
        await using var provider = Build(configure: options => options.SignIn.RequireConfirmedEmail = true);
        await using var scope = provider.CreateAsyncScope();
        await CreateUserAsync(scope.ServiceProvider);

        Assert.Null(await LoginAsync(scope.ServiceProvider));
    }

    [Fact]
    public async Task The_defaults_require_long_passwords_and_a_strong_hash()
    {
        await using var provider = Build();
        await using var scope = provider.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        var tooShort = await users.CreateAsync(new AppUser { UserName = "luca" }, "Aa1!Aa1!Aa1");
        var longEnough = await users.CreateAsync(new AppUser { UserName = "marta" }, "abcdefghijkl");

        Assert.Equal("PasswordTooShort", Assert.Single(tooShort.Errors).Code);
        Assert.True(longEnough.Succeeded);
        Assert.Equal(220_000, scope.ServiceProvider.GetRequiredService<IOptions<PasswordHasherOptions>>().Value.IterationCount);
    }

    private static ServiceProvider BuildFromSettings(Dictionary<string, string?> settings, Action<IdentityOptions>? configure = null,
        Action<IServiceCollection>? after = null)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddTokenIdentity<AppUser>(configuration, configure: configure);
        after?.Invoke(services);

        return services.BuildServiceProvider();
    }

    private static IdentityOptions Options(ServiceProvider provider)
        => provider.GetRequiredService<IOptions<IdentityOptions>>().Value;

    [Fact]
    public async Task The_options_are_read_from_the_section_and_win_over_the_code()
    {
        await using var provider = BuildFromSettings(
            new()
            {
                ["Identity:Password:RequiredLength"] = "16",
                ["Identity:Lockout:MaxFailedAccessAttempts"] = "3",
                ["Identity:Lockout:DefaultLockoutTimeSpan"] = "00:10:00",
                ["Identity:SignIn:RequireConfirmedEmail"] = "true"
            },
            options => options.Password.RequiredLength = 14,
            services => services.Configure<IdentityOptions>(options => options.Lockout.MaxFailedAccessAttempts = 4));

        var options = Options(provider);

        Assert.Equal(16, options.Password.RequiredLength);
        Assert.Equal(3, options.Lockout.MaxFailedAccessAttempts);
        Assert.Equal(TimeSpan.FromMinutes(10), options.Lockout.DefaultLockoutTimeSpan);
        Assert.True(options.SignIn.RequireConfirmedEmail);
    }

    [Fact]
    public async Task Without_the_section_the_safe_defaults_and_the_code_remain()
    {
        await using var provider = BuildFromSettings([], options => options.Password.RequiredLength = 14);

        var options = Options(provider);

        Assert.Equal(14, options.Password.RequiredLength);
        Assert.Equal(5, options.Lockout.MaxFailedAccessAttempts);
        Assert.Equal(TimeSpan.FromMinutes(5), options.Lockout.DefaultLockoutTimeSpan);
    }

    [Theory]
    [InlineData("Password:RequiredLength", "11")]
    [InlineData("Password:RequiredLength", "-1")]
    [InlineData("Lockout:MaxFailedAccessAttempts", "6")]
    [InlineData("Lockout:MaxFailedAccessAttempts", "0")]
    [InlineData("Lockout:DefaultLockoutTimeSpan", "00:04:59")]
    [InlineData("Lockout:DefaultLockoutTimeSpan", "-00:10:00")]
    [InlineData("Lockout:AllowedForNewUsers", "false")]
    public async Task A_weak_value_in_the_configuration_stops_the_startup(string key, string value)
    {
        await using var provider = BuildFromSettings(new() { [$"Identity:{key}"] = value });

        var error = Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IStartupValidator>().Validate());

        Assert.Contains(key.Replace(':', '.'), error.Message);
    }

    [Theory]
    [InlineData("Password:RequiredLength", "twelve")]
    [InlineData("Lockout:DefaultLockoutTimeSpan", "'; DROP TABLE users;--")]
    public async Task A_value_that_cannot_be_read_stops_the_startup(string key, string value)
    {
        await using var provider = BuildFromSettings(new() { [$"Identity:{key}"] = value });

        Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<IStartupValidator>().Validate());
    }

    [Fact]
    public async Task A_weak_value_set_in_the_code_stops_the_startup_too()
    {
        await using var provider = Build(configure: options => options.Password.RequiredLength = 8);

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IStartupValidator>().Validate());
    }

    [Theory]
    [InlineData(219_999, PasswordHasherCompatibilityMode.IdentityV3)]
    [InlineData(1_000, PasswordHasherCompatibilityMode.IdentityV3)]
    [InlineData(220_000, PasswordHasherCompatibilityMode.IdentityV2)]
    public async Task A_weak_password_hash_stops_the_startup(int iterations, PasswordHasherCompatibilityMode mode)
    {
        await using var provider = BuildFromSettings([], after: services => services.Configure<PasswordHasherOptions>(options =>
        {
            options.IterationCount = iterations;
            options.CompatibilityMode = mode;
        }));

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IStartupValidator>().Validate());
    }

    private sealed class CountingHasher : PasswordHasher<AppUser>
    {
        public int Verifications { get; private set; }

        public override PasswordVerificationResult VerifyHashedPassword(AppUser user, string hashedPassword, string providedPassword)
        {
            Verifications++;

            return base.VerifyHashedPassword(user, hashedPassword, providedPassword);
        }
    }
}
