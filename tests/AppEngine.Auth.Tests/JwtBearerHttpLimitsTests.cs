using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using AppEngine.Auth.JwtBearer;
using AppEngine.Auth.JwtBearer.Settings;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace AppEngine.Auth.Tests;

// Verifica i limiti dei token sulle richieste HTTP reali, non solo sul servizio JwtBearerService.
public class JwtBearerHttpLimitsTests
{
    private const string Key = "unit-test-signing-key-with-at-least-32-bytes!!";

    [Fact]
    public async Task ProtectedEndpoint_ValidSmallToken_ReturnsOk()
    {
        await using var app = await StartAppAsync();
        var token = await CreateTokenAsync([new Claim("tenant", "acme")]);

        var status = await GetSecureAsync(app, token);

        Assert.Equal(HttpStatusCode.OK, status);
    }

    [Fact]
    public async Task ProtectedEndpoint_TokenLargerThanLimit_IsRejectedWithUnauthorized()
    {
        await using var app = await StartAppAsync();

        // Firma valida: il rifiuto dipende solo dalla dimensione, che supera gli 8192 byte predefiniti.
        var token = await CreateTokenAsync([new Claim("payload", new string('a', 9000))]);

        var status = await GetSecureAsync(app, token);

        Assert.Equal(HttpStatusCode.Unauthorized, status);
    }

    [Fact]
    public async Task ProtectedEndpoint_TooManyClaims_IsRejectedWithUnauthorized()
    {
        await using var app = await StartAppAsync();

        // Firma valida: i claim (70 più quelli standard) superano il limite predefinito di 64.
        var claims = Enumerable.Range(0, 70).Select(index => new Claim($"c{index}", "v")).ToList();
        var token = await CreateTokenAsync(claims);

        var status = await GetSecureAsync(app, token);

        Assert.Equal(HttpStatusCode.Unauthorized, status);
    }

    [Fact]
    public async Task ProtectedEndpoint_TokenWithAnotherHmacAlgorithm_IsRejectedWithUnauthorized()
    {
        // HS512 richiede una chiave di almeno 64 byte: la stessa chiave è usata per l'app e per il token.
        const string longKey = "unit-test-signing-key-long-enough-for-hmac-sha512-0123456789abcdef!!";
        await using var app = await StartAppAsync(longKey);

        // Firma HS512 con la stessa chiave: la firma è valida, ma l'algoritmo non è quello configurato (HS256).
        var token = await CreateTokenAsync([new Claim("tenant", "acme")], SecurityAlgorithms.HmacSha512, longKey);

        var status = await GetSecureAsync(app, token);

        Assert.Equal(HttpStatusCode.Unauthorized, status);
    }

    // Crea un'applicazione di test con un endpoint protetto e lo schema JWT configurato dalla sezione JwtSettings.
    private static async Task<WebApplication> StartAppAsync(string key = Key)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["JwtSettings:JwtBearer:SecurityKey"] = key,
        });
        builder.Services.AddSimpleAuthentication(builder.Configuration, "JwtSettings");

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapGet("/secure", () => Results.Ok()).RequireAuthorization();

        await app.StartAsync();

        return app;
    }

    // Crea un token firmato con la stessa chiave dell'applicazione di test.
    private static Task<string> CreateTokenAsync(IList<Claim> claims, string algorithm = SecurityAlgorithms.HmacSha256, string key = Key) =>
        new JwtBearerService(Options.Create(new JwtBearerSettings { SecurityKey = key, Algorithm = algorithm })).CreateTokenAsync("mario", claims);

    // Invia la richiesta protetta con il token e restituisce solo lo stato della risposta.
    private static async Task<HttpStatusCode> GetSecureAsync(WebApplication app, string token)
    {
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await client.GetAsync("/secure");

        return response.StatusCode;
    }
}
