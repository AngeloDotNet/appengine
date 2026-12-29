![AppEngine.Auth](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner-auth.png)

# TinyAppEngine.Auth

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Autenticazione JWT Bearer per ASP.NET Core, configurata da `appsettings.json`: creazione, validazione e rinnovo dei token. Fa parte di [AppEngine](https://github.com/AngeloDotNet/appengine).

## Funzionalità

- Registra lo schema JWT Bearer dalla sezione di configurazione indicata.
- Valida firma, `exp` e, quando configurati, `iss` e `aud`; accetta solo l'algoritmo configurato (mai `none`).
- Fornisce `IJwtBearerService` per creare, validare e rinnovare i token.
- Fornisce `ClaimExtensions` per leggere i claim in modo tipizzato.

## Installazione

Serve il **.NET 10 SDK**. Il pacchetto è sul feed privato BaGet: la configurazione di `nuget.config` è in [Installazione](https://github.com/AngeloDotNet/appengine/blob/main/docs/installazione.md).

```bash
dotnet add package TinyAppEngine.Auth
```

## Uso

```csharp
using AppEngine.Auth;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSimpleAuthentication(builder.Configuration, "JwtSettings");

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/status", () => TypedResults.NoContent()).RequireAuthorization();

app.Run();
```

Con questo esempio `/status` risponde `401` senza un token valido.

### Creare, validare e rinnovare un token

```csharp
using System.Security.Claims;
using AppEngine.Auth.Interfaces;

app.MapPost("/token", async (IJwtBearerService jwt) =>
{
    List<Claim> claims = [new(ClaimTypes.Role, "admin")];

    var token = await jwt.CreateTokenAsync("mario", claims);
    var result = await jwt.TryValidateTokenAsync(token);       // IsValid, Principal, Exception
    var refreshed = await jwt.RefreshTokenAsync(token);        // nuovo token dagli stessi claim

    return TypedResults.Ok(new { token, refreshed, result.IsValid });
});
```

L'endpoint dell'esempio non controlla chi chiama: in un'applicazione il token si rilascia solo dopo aver verificato le credenziali (per il login con utente e password c'è [TinyAppEngine.Auth.Identity](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Auth.Identity/README.md)).

- `ExpirationTime` va sempre impostato: è la durata dei token creati. `absoluteExpiration` la sostituisce per il singolo token.
- `ValidateTokenAsync` restituisce il `ClaimsPrincipal` oppure genera `SecurityTokenException`; `TryValidateTokenAsync` non genera eccezioni.
- Il rinnovo non revoca il token precedente. Con `validateLifetime: false` si rinnova anche un token scaduto: va usato solo dopo un altro controllo sull'identità del chiamante.
- `JwtBearerService` si può estendere: i suoi metodi sono `virtual`.
- Se nel DI è registrato un `TimeProvider`, date di emissione e scadenza dei token usano quell'orologio; la validazione usa sempre l'ora di sistema.

### Leggere i claim

```csharp
using AppEngine.Auth.Abstractions;

var tenantId = user.GetClaimValue<Guid>("tenant_id");
var roles = user.GetClaimValues(ClaimTypes.Role);
var hasEmail = user.HasClaim(ClaimTypes.Email);
```

I nomi dei claim di utente e ruolo si cambiano con `NameClaimType` e `RoleClaimType`; lo schema e l'algoritmo con `SchemeName` (default `Bearer`) e `Algorithm` (default `HS256`).

Per gli access token di un realm Keycloak si usa invece [TinyAppEngine.Auth.Keycloak](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Auth.Keycloak/README.md).

## Configurazione

```json
{
  "JwtSettings": {
    "JwtBearer": {
      "SchemeName": "Bearer",
      "Algorithm": "HS256",
      "SecurityKey": "CHANGE-ME-placeholder-not-a-real-key",
      "Issuers": [ "https://auth.example.test" ],
      "Audiences": [ "api.example.test" ],
      "ExpirationTime": "00:15:00",
      "ClockSkew": "00:05:00",
      "MaxTokenSizeBytes": 8192,
      "MaxClaims": 64
    }
  }
}
```

- `SecurityKey` è un segnaposto: il valore reale arriva da una variabile d'ambiente (`JwtSettings__JwtBearer__SecurityKey`), mai dal repository.
- `ExpirationTime` è obbligatorio e maggiore di zero. Una scadenza passata esplicitamente a `CreateTokenAsync` o `RefreshTokenAsync` prevale.
- `ClockSkew` ha come default 5 minuti, la tolleranza di ASP.NET Core.
- `Issuers` e `Audiences`, se presenti, sono verificati; se assenti non lo sono.
- `MaxTokenSizeBytes` (default 8192) e `MaxClaims` (default 64) limitano la dimensione e il numero di claim di un token. Valgono sia per le richieste HTTP sia per `IJwtBearerService`: un token oltre il limite è rifiutato prima della verifica della firma.
- Con un algoritmo HMAC la chiave deve avere una lunghezza minima in byte: 32 per `HS256` (default), 48 per `HS384`, 64 per `HS512`.
- Le impostazioni si validano all'avvio: una chiave mancante o troppo corta per l'algoritmo, un `ExpirationTime` mancante o non positivo, un `ClockSkew` negativo o un limite non positivo impediscono di avviare l'applicazione.

## Sicurezza

- La chiave di firma è un segreto: va in una variabile d'ambiente o nei User Secrets, mai nel repository. Chi la conosce può firmare token accettati dall'applicazione, quindi va sostituita se esposta.
- Un token senza firma (`alg: none`) non è mai accettato.
- Il middleware HTTP accetta solo l'algoritmo configurato: un token firmato con un altro algoritmo HMAC, anche se la chiave è la stessa, è rifiutato con 401.
- Un token oltre `MaxTokenSizeBytes` o con più di `MaxClaims` claim viene rifiutato prima della verifica della firma.
- Una configurazione non valida (chiave mancante o troppo corta, `ExpirationTime` mancante, `ClockSkew` negativo, limiti non positivi) blocca l'avvio: l'applicazione non parte con impostazioni deboli.

## Note e limiti

### Struttura

| Cartella | Contenuto |
|---|---|
| `Interfaces/` | `IJwtBearerService` |
| `JwtBearer/` | `JwtBearerService`, `JwtBearerValidationResult` |
| `Options/` | `JwtBearerSettings` e il suo validatore |
| `Abstractions/` | `ClaimExtensions` |
| radice | `SimpleAuthenticationExtensions` (registrazione) |

Il pacchetto `TinyAppEngine.Tools` dipende da questo pacchetto per gli schemi di sicurezza di OpenAPI.

## Compatibilità

- **Framework:** .NET 10 (`net10.0`), ASP.NET Core 10.
- **Dipendenze:** `Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.16 e `Microsoft.Bcl.Cryptography` 10.0.16, versioni fissate in `Directory.Packages.props`.
- **Pacchetti AppEngine:** nessuno. È usato da `TinyAppEngine.Tools`.

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
