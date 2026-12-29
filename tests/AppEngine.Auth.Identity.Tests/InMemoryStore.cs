namespace AppEngine.Auth.Identity.Tests;

internal sealed class AppUser
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string? UserName { get; set; }
    public string? NormalizedUserName { get; set; }
    public string? PasswordHash { get; set; }
    public string? SecurityStamp { get; set; }
    public string? Email { get; set; }
    public bool EmailConfirmed { get; set; }
    public bool TwoFactorEnabled { get; set; }
    public bool LockoutEnabled { get; set; }
    public DateTimeOffset? LockoutEnd { get; set; }
    public int AccessFailedCount { get; set; }
    public List<string> Roles { get; } = [];
    public List<Claim> Claims { get; } = [];
}

internal sealed class AppRole
{
    public string Name { get; set; } = "";
}

/// <summary>Archivio degli utenti in memoria: il servizio usa solo UserManager, non serve un database.</summary>
internal sealed class InMemoryStore :
    IUserPasswordStore<AppUser>, IUserLockoutStore<AppUser>, IUserRoleStore<AppUser>, IUserClaimStore<AppUser>,
    IUserTwoFactorStore<AppUser>, IUserEmailStore<AppUser>, IUserSecurityStampStore<AppUser>, IRoleStore<AppRole>
{
    private readonly ConcurrentDictionary<string, AppUser> users = new();

    private static Task<IdentityResult> Success() => Task.FromResult(IdentityResult.Success);

    public Task<IdentityResult> CreateAsync(AppUser user, CancellationToken token)
    {
        users[user.Id] = user;

        return Success();
    }

    public Task<IdentityResult> UpdateAsync(AppUser user, CancellationToken token) => Success();
    public Task<IdentityResult> DeleteAsync(AppUser user, CancellationToken token) => Success();
    public Task<AppUser?> FindByIdAsync(string userId, CancellationToken token) => Task.FromResult(users.GetValueOrDefault(userId));
    public Task<AppUser?> FindByNameAsync(string normalizedUserName, CancellationToken token)
        => Task.FromResult(users.Values.FirstOrDefault(user => user.NormalizedUserName == normalizedUserName));
    public Task<string> GetUserIdAsync(AppUser user, CancellationToken token) => Task.FromResult(user.Id);
    public Task<string?> GetUserNameAsync(AppUser user, CancellationToken token) => Task.FromResult(user.UserName);
    public Task SetUserNameAsync(AppUser user, string? userName, CancellationToken token) => Set(() => user.UserName = userName);
    public Task<string?> GetNormalizedUserNameAsync(AppUser user, CancellationToken token) => Task.FromResult(user.NormalizedUserName);
    public Task SetNormalizedUserNameAsync(AppUser user, string? name, CancellationToken token) => Set(() => user.NormalizedUserName = name);

    public Task SetPasswordHashAsync(AppUser user, string? hash, CancellationToken token) => Set(() => user.PasswordHash = hash);
    public Task<string?> GetPasswordHashAsync(AppUser user, CancellationToken token) => Task.FromResult(user.PasswordHash);
    public Task<bool> HasPasswordAsync(AppUser user, CancellationToken token) => Task.FromResult(user.PasswordHash is not null);

    public Task<DateTimeOffset?> GetLockoutEndDateAsync(AppUser user, CancellationToken token) => Task.FromResult(user.LockoutEnd);
    public Task SetLockoutEndDateAsync(AppUser user, DateTimeOffset? end, CancellationToken token) => Set(() => user.LockoutEnd = end);
    public Task<int> IncrementAccessFailedCountAsync(AppUser user, CancellationToken token) => Task.FromResult(++user.AccessFailedCount);
    public Task ResetAccessFailedCountAsync(AppUser user, CancellationToken token) => Set(() => user.AccessFailedCount = 0);
    public Task<int> GetAccessFailedCountAsync(AppUser user, CancellationToken token) => Task.FromResult(user.AccessFailedCount);
    public Task<bool> GetLockoutEnabledAsync(AppUser user, CancellationToken token) => Task.FromResult(user.LockoutEnabled);
    public Task SetLockoutEnabledAsync(AppUser user, bool enabled, CancellationToken token) => Set(() => user.LockoutEnabled = enabled);

    public Task AddToRoleAsync(AppUser user, string roleName, CancellationToken token) => Set(() => user.Roles.Add(roleName));
    public Task RemoveFromRoleAsync(AppUser user, string roleName, CancellationToken token) => Set(() => user.Roles.Remove(roleName));
    public Task<IList<string>> GetRolesAsync(AppUser user, CancellationToken token) => Task.FromResult<IList<string>>(user.Roles);
    public Task<bool> IsInRoleAsync(AppUser user, string roleName, CancellationToken token) => Task.FromResult(user.Roles.Contains(roleName));
    public Task<IList<AppUser>> GetUsersInRoleAsync(string roleName, CancellationToken token)
        => Task.FromResult<IList<AppUser>>([.. users.Values.Where(user => user.Roles.Contains(roleName))]);

    public Task<IList<Claim>> GetClaimsAsync(AppUser user, CancellationToken token) => Task.FromResult<IList<Claim>>(user.Claims);
    public Task AddClaimsAsync(AppUser user, IEnumerable<Claim> claims, CancellationToken token) => Set(() => user.Claims.AddRange(claims));
    public Task ReplaceClaimAsync(AppUser user, Claim claim, Claim newClaim, CancellationToken token) => Task.CompletedTask;
    public Task RemoveClaimsAsync(AppUser user, IEnumerable<Claim> claims, CancellationToken token) => Task.CompletedTask;
    public Task<IList<AppUser>> GetUsersForClaimAsync(Claim claim, CancellationToken token) => Task.FromResult<IList<AppUser>>([]);

    public Task SetTwoFactorEnabledAsync(AppUser user, bool enabled, CancellationToken token) => Set(() => user.TwoFactorEnabled = enabled);
    public Task<bool> GetTwoFactorEnabledAsync(AppUser user, CancellationToken token) => Task.FromResult(user.TwoFactorEnabled);

    public Task SetEmailAsync(AppUser user, string? email, CancellationToken token) => Set(() => user.Email = email);
    public Task<string?> GetEmailAsync(AppUser user, CancellationToken token) => Task.FromResult(user.Email);
    public Task<bool> GetEmailConfirmedAsync(AppUser user, CancellationToken token) => Task.FromResult(user.EmailConfirmed);
    public Task SetEmailConfirmedAsync(AppUser user, bool confirmed, CancellationToken token) => Set(() => user.EmailConfirmed = confirmed);
    public Task<AppUser?> FindByEmailAsync(string normalizedEmail, CancellationToken token) => Task.FromResult<AppUser?>(null);
    public Task<string?> GetNormalizedEmailAsync(AppUser user, CancellationToken token) => Task.FromResult(user.Email?.ToUpperInvariant());
    public Task SetNormalizedEmailAsync(AppUser user, string? email, CancellationToken token) => Task.CompletedTask;

    public Task SetSecurityStampAsync(AppUser user, string stamp, CancellationToken token) => Set(() => user.SecurityStamp = stamp);
    public Task<string?> GetSecurityStampAsync(AppUser user, CancellationToken token) => Task.FromResult(user.SecurityStamp);

    public Task<IdentityResult> CreateAsync(AppRole role, CancellationToken token) => Success();
    public Task<IdentityResult> UpdateAsync(AppRole role, CancellationToken token) => Success();
    public Task<IdentityResult> DeleteAsync(AppRole role, CancellationToken token) => Success();
    public Task<string> GetRoleIdAsync(AppRole role, CancellationToken token) => Task.FromResult(role.Name);
    public Task<string?> GetRoleNameAsync(AppRole role, CancellationToken token) => Task.FromResult<string?>(role.Name);
    public Task SetRoleNameAsync(AppRole role, string? roleName, CancellationToken token) => Set(() => role.Name = roleName!);
    public Task<string?> GetNormalizedRoleNameAsync(AppRole role, CancellationToken token) => Task.FromResult<string?>(role.Name);
    public Task SetNormalizedRoleNameAsync(AppRole role, string? name, CancellationToken token) => Task.CompletedTask;
    Task<AppRole?> IRoleStore<AppRole>.FindByIdAsync(string roleId, CancellationToken token) => Task.FromResult<AppRole?>(null);
    Task<AppRole?> IRoleStore<AppRole>.FindByNameAsync(string name, CancellationToken token) => Task.FromResult<AppRole?>(null);

    public void Dispose()
    {
    }

    private static Task Set(Action change)
    {
        change();

        return Task.CompletedTask;
    }
}
