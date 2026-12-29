![AppEngine.Security](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner-security.png)

# TinyAppEngine.Security

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Header di sicurezza e rate limiting per ASP.NET Core. Fa parte di [AppEngine](https://github.com/AngeloDotNet/appengine).

## Funzionalità

- `UseSecurityHeaders()`: aggiunge gli header di sicurezza a ogni risposta, comprese quelle di errore.
- `AddDefaultRateLimiting()`: limite per utente autenticato, o per indirizzo per le richieste anonime, e politica stretta per gli endpoint di accesso.
- Oltre il limite la risposta è `429` con `Retry-After` e ProblemDetails.

## Installazione

Serve il **.NET 10 SDK**. Il pacchetto è sul feed privato BaGet: la configurazione di `nuget.config` è in [Installazione](https://github.com/AngeloDotNet/appengine/blob/main/docs/installazione.md).

```shell
dotnet add package TinyAppEngine.Security
```

## Uso

```csharp
using AppEngine.Security;
using AppEngine.Security.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDefaultRateLimiting();

var app = builder.Build();

app.UseSecurityHeaders();   // per primo
app.UseAuthentication();
app.UseRateLimiter();       // dopo l'autenticazione, altrimenti conta solo per indirizzo
app.UseAuthorization();

app.MapPost("/login", () => Results.Ok()).RequireRateLimiting(RateLimitPolicyNames.Strict);

app.Run();
```

## Configurazione

### Header predefiniti

| Header | Valore | Proprietà |
|---|---|---|
| `X-Content-Type-Options` | `nosniff` | `ContentTypeOptions` |
| `X-Frame-Options` | `DENY` | `FrameOptions` |
| `Referrer-Policy` | `no-referrer` | `ReferrerPolicy` |
| `Permissions-Policy` | `camera=(), geolocation=(), microphone=(), payment=(), usb=()` | `PermissionsPolicy` |
| `Content-Security-Policy` | `default-src 'none'; frame-ancestors 'none'` | `ContentSecurityPolicy` |
| `Content-Security-Policy` (risposte HTML) | `frame-ancestors 'none'; base-uri 'self'; object-src 'none'` | `HtmlContentSecurityPolicy` |
| `Cache-Control` (richieste autenticate) | `no-store` | `NoStoreForAuthenticatedResponses` |

Un header già impostato dall'endpoint non viene sostituito. Un valore vuoto o `null` toglie l'header:

```csharp
builder.Services.AddSecurityHeaders(options => options.FrameOptions = null);
```

### Limiti predefiniti

| Proprietà | Valore | A chi si applica |
|---|---|---|
| `AnonymousPermitLimit` | 100 | indirizzo, richieste anonime |
| `AuthenticatedPermitLimit` | 300 | utente autenticato |
| `Window` | 1 minuto | limite globale |
| `StrictPermitLimit` | 5 | indirizzo, politica `Strict` |
| `StrictWindow` | 1 minuto | politica `Strict` |

```csharp
builder.Services.AddDefaultRateLimiting(options => options.AuthenticatedPermitLimit = 600);
// oppure dalla configurazione
builder.Services.Configure<RateLimitingOptions>(builder.Configuration.GetSection("RateLimiting"));
```

## Note e limiti

- **Limiti dell'applicazione:** un `GlobalLimiter` o un `OnRejected` impostati **prima** di `AddDefaultRateLimiting()` restano validi (i due limiti si sommano); impostati **dopo**, sostituiscono quelli del pacchetto.
- **Valori degli header:** sono ammessi solo caratteri ASCII stampabili, altrimenti l'applicazione non parte.
- **Dietro un reverse proxy** serve `UseForwardedHeaders` come primo middleware, con i proxy fidati indicati in modo esplicito: senza, tutti i client risultano avere l'indirizzo del proxy e condividono lo stesso limite.
- **Più repliche:** i contatori stanno in memoria, quindi ogni replica conta per conto suo.
- **IPv6:** il conteggio è per rete `/64`, non per singolo indirizzo.
- **HSTS** non è incluso: si usa `app.UseHsts()` di ASP.NET Core.
- **Pagine HTML:** la politica predefinita non limita script e stili; un'app che serve pagine proprie dovrebbe impostarne una più stretta in `HtmlContentSecurityPolicy`.

## Compatibilità

- **Framework:** .NET 10 (`net10.0`), ASP.NET Core 10.
- **Dipendenze:** nessuna oltre al framework.
- **Pacchetti AppEngine:** nessuno.

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
