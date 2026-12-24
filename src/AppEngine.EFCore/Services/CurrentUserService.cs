using AppEngine.EFCore.Services.Interfaces;
using Microsoft.AspNetCore.Http;

namespace AppEngine.EFCore.Services;

/// <summary>
/// Resolves the current user from the HTTP context.
/// </summary>
public class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    /// <inheritdoc />
    public string? UserName => httpContextAccessor.HttpContext?.User?.Identity?.Name;
}