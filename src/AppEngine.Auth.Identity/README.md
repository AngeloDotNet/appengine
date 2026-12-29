![AppEngine.Auth.Identity](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner-auth-identity.png)

# TinyAppEngine.Auth.Identity

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Login con utente e password di ASP.NET Core Identity e rilascio del JWT di `TinyAppEngine.Auth`. Fa parte di [AppEngine](https://github.com/AngeloDotNet/appengine).

## Funzionalità

- `AddTokenIdentity<TUser>()`: registra Identity con impostazioni sicure e il servizio `IIdentityTokenService`.
- Il token contiene l'identificativo (`sub`), il nome, i ruoli e i claim dell'utente.
- Opzioni di Identity leggibili da `appsettings.json`, con minimi di sicurezza controllati all'avvio.
- Blocco dell'account dopo le password sbagliate; la risposta non rivela se l'utente esiste.

Il pacchetto non è nel metapacchetto `TinyAppEngine`. Non gestisce registrazione, conferma email, reset della password, secondo fattore né refresh token.

## Installazione

Serve il **.NET 10 SDK**. Il pacchetto è sul feed privato BaGet: la configurazione di `nuget.config` è in [Installazione](https://github.com/AngeloDotNet/appengine/blob/main/docs/installazione.md).

```shell
dotnet add package TinyAppEngine.Auth.Identity
dotnet add package Microsoft.AspNetCore.Identity.EntityFrameworkCore
```

Il secondo pacchetto serve per salvare gli utenti con EF Core; il database lo sceglie l'applicazione.

## Uso

```csharp
using AppEngine.Auth;
using AppEngine.Auth.Identity;
using AppEngine.Auth.Identity.Interfaces;
using AppEngine.Security;
using AppEngine.Security.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSimpleAuthentication(builder.Configuration, "JwtSettings");
builder.Services.AddTokenIdentity<IdentityUser>()
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AppDbContext>();
builder.Services.AddDefaultRateLimiting();

var app = builder.Build();

app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapPost("/login", async (LoginRequest request, IIdentityTokenService tokens, CancellationToken cancellationToken) =>
    await tokens.CreateTokenAsync(request.UserName, request.Password, cancellationToken) is { } token
        ? Results.Ok(new { token })
        : Results.Unauthorized())
    .RequireRateLimiting(RateLimitPolicyNames.Strict);

app.Run();

public sealed record LoginRequest(string UserName, string Password);
```

Il limite di richieste dell'esempio viene da [`TinyAppEngine.Security`](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Security/README.md), da installare a parte: sull'endpoint di login un limite va sempre previsto. `CreateTokenAsync` restituisce `null` quando il token non viene rilasciato (credenziali errate, account bloccato o non ammesso, secondo fattore attivo). La sezione `JwtSettings` è quella di [TinyAppEngine.Auth](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Auth/README.md).

## Configurazione

### Impostazioni predefinite

| Impostazione | Valore |
|---|---|
| Lunghezza minima della password | 12 caratteri, senza regole di composizione |
| Tentativi prima del blocco | 5 |
| Durata del blocco | 5 minuti |
| Iterazioni dell'hash (PBKDF2-HMAC-SHA512) | 220.000 |

Si cambiano con il parametro del metodo:

```csharp
builder.Services.AddTokenIdentity<IdentityUser>(options => options.Password.RequiredLength = 15);
```

Le iterazioni si possono solo aumentare, con `Configure<PasswordHasherOptions>` dopo `AddTokenIdentity`; non si leggono dalla sezione di configurazione.

### Configurazione da appsettings.json

```csharp
builder.Services.AddTokenIdentity<IdentityUser>(builder.Configuration);
```

```json
{
  "Identity": {
    "Password": { "RequiredLength": 15 },
    "Lockout": { "MaxFailedAccessAttempts": 3, "DefaultLockoutTimeSpan": "00:10:00" },
    "SignIn": { "RequireConfirmedEmail": true }
  }
}
```

La sezione ha la struttura di `IdentityOptions`; il nome si può cambiare con il secondo parametro. Se la sezione manca, o il nome è scritto male, restano i valori predefiniti. Un valore della sezione vince su quello impostato nel codice.

## Sicurezza

### Minimi di sicurezza

L'applicazione non si avvia se un valore, impostato nel codice o nella configurazione, è più debole di questi:

| Impostazione | Consentito |
|---|---|
| `Password:RequiredLength` | almeno 12 |
| `Lockout:MaxFailedAccessAttempts` | da 1 a 5 |
| `Lockout:DefaultLockoutTimeSpan` | almeno 5 minuti |
| `Lockout:AllowedForNewUsers` | solo `true` |
| Iterazioni dell'hash (solo da codice) | almeno 220.000, in formato `IdentityV3` |

## Note e limiti

- **Secondo fattore:** a un utente che lo ha attivo non viene rilasciato alcun token.
- **Revoca:** il token resta valido fino alla scadenza anche se l'account viene bloccato o la password cambia; conviene una durata breve.
- **Limiti del token:** `TinyAppEngine.Auth` rifiuta per default i token oltre 64 claim o 8192 byte (`MaxClaims`, `MaxTokenSizeBytes`): da tenere presente per utenti con molti ruoli.
- **Password esistenti:** quelle salvate con meno iterazioni vengono aggiornate al primo accesso riuscito.

## Compatibilità

- **Framework:** .NET 10 (`net10.0`), ASP.NET Core 10.
- **Dipendenze:** nessuna oltre al framework.
- **Pacchetti AppEngine:** `TinyAppEngine.Auth`.

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
