namespace AppEngine.EFCore.Services;

/// <summary>
/// Resolves the current user from the claims of the HTTP context.
/// </summary>
public sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    /// <inheritdoc />
    public string? UserName => User?.Identity?.Name;

    /// <inheritdoc />
    /// <remarks>Reads the standard <c>sub</c> claim first, then <see cref="ClaimTypes.NameIdentifier"/>.</remarks>
    public string? UserId => User?.FindFirst("sub")?.Value ?? User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

    /// <inheritdoc />
    public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;

    // Utente della richiesta corrente; null fuori da una richiesta HTTP.
    private ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;
}
