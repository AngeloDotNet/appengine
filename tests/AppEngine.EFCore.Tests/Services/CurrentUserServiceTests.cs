using System.Security.Claims;
using AppEngine.EFCore.Services;
using Microsoft.AspNetCore.Http;

namespace AppEngine.EFCore.Tests.Services;

public class CurrentUserServiceTests
{
    [Fact]
    public void UserName_NoHttpContext_ReturnsNull() =>
        Assert.Null(new CurrentUserService(new HttpContextAccessor()).UserName);

    [Fact]
    public void UserName_Anonymous_ReturnsNull()
    {
        var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };

        Assert.Null(new CurrentUserService(accessor).UserName);
    }

    [Fact]
    public void UserName_Authenticated_ReturnsIdentityName()
    {
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "mario")], "test"))
        };

        Assert.Equal("mario", new CurrentUserService(new HttpContextAccessor { HttpContext = context }).UserName);
    }

    [Fact]
    public void UserId_NoHttpContext_ReturnsNullAndNotAuthenticated()
    {
        var service = new CurrentUserService(new HttpContextAccessor());

        Assert.Null(service.UserId);
        Assert.False(service.IsAuthenticated);
    }

    [Fact]
    public void UserId_Anonymous_ReturnsNullAndNotAuthenticated()
    {
        var service = new CurrentUserService(new HttpContextAccessor { HttpContext = new DefaultHttpContext() });

        Assert.Null(service.UserId);
        Assert.False(service.IsAuthenticated);
    }

    [Fact]
    public void UserId_SubClaim_IsPreferredOverNameIdentifier()
    {
        var context = CreateContext(new Claim("sub", "sub-123"), new Claim(ClaimTypes.NameIdentifier, "nameid-456"));

        Assert.Equal("sub-123", new CurrentUserService(new HttpContextAccessor { HttpContext = context }).UserId);
    }

    [Fact]
    public void UserId_OnlyNameIdentifier_ReturnsNameIdentifier()
    {
        var context = CreateContext(new Claim(ClaimTypes.NameIdentifier, "nameid-456"));

        Assert.Equal("nameid-456", new CurrentUserService(new HttpContextAccessor { HttpContext = context }).UserId);
    }

    [Fact]
    public void IsAuthenticated_AuthenticatedUser_ReturnsTrue()
    {
        var context = CreateContext(new Claim("sub", "sub-123"));

        Assert.True(new CurrentUserService(new HttpContextAccessor { HttpContext = context }).IsAuthenticated);
    }

    // Crea una richiesta con un utente autenticato con i claim indicati.
    private static DefaultHttpContext CreateContext(params Claim[] claims) => new()
    {
        User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"))
    };
}
