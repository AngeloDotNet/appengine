![AppEngine.Auth.Keycloak](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner-auth-keycloak.png)

# TinyAppEngine.Auth.Keycloak

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Protegge un'API ASP.NET Core con gli access token di un realm Keycloak. Fa parte di [AppEngine](https://github.com/AngeloDotNet/appengine).

## Funzionalità

- `AddKeycloakAuthentication()`: verifica firma, issuer, audience e scadenza con le chiavi pubblicate dal realm.
- I ruoli di realm e quelli del client diventano ruoli .NET, usabili con `RequireRole`.
- ID token e refresh token sono rifiutati.
- Gli eventi di `JwtBearerOptions` restano liberi (per esempio per SignalR): i controlli stanno nel gestore del token. Sostituire `TokenHandlers` li toglie.
- Configurazione verificata all'avvio.

Il pacchetto non è nel metapacchetto `TinyAppEngine` e non gestisce utenti o login: quelli restano in Keycloak.

## Installazione

Serve il **.NET 10 SDK**. Il pacchetto è sul feed privato BaGet: la configurazione di `nuget.config` è in [Installazione](https://github.com/AngeloDotNet/appengine/blob/main/docs/installazione.md).

```shell
dotnet add package TinyAppEngine.Auth.Keycloak
```

## Uso

```csharp
using AppEngine.Auth.Keycloak;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddKeycloakAuthentication(builder.Configuration);

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/admin", () => TypedResults.NoContent()).RequireAuthorization(policy => policy.RequireRole("admin"));

app.Run();
```

## Configurazione

```json
{
  "Keycloak": {
    "Authority": "https://sso.example.com/realms/orders",
    "Audience": "orders-api"
  }
}
```

| Chiave | Default | Significato |
|---|---|---|
| `Authority` | obbligatoria | Indirizzo del realm. |
| `Audience` | obbligatoria | Destinatario che il token deve avere. |
| `ClientId` | `Audience` | Client di cui si leggono i ruoli. |
| `RequireHttpsMetadata` | `true` | Da disattivare solo in sviluppo. |
| `NameClaimType` | `preferred_username` | Claim usato come nome utente. |
| `ClockSkew` | 30 secondi | Tolleranza sulla scadenza. |

## Note e limiti

- **Audience:** Keycloak non mette per forza l'API tra i destinatari del token. Si aggiunge al client che chiede il token un mapper di tipo *Audience*.
- **Nomi dei ruoli:** ruoli di realm e ruoli del client finiscono nello stesso insieme, quindi un nome uguale nei due vale come lo stesso ruolo. I ruoli degli altri client sono ignorati.
- **Claim:** restano con i nomi del token (`sub`, `preferred_username`), senza la conversione nei tipi di `ClaimTypes`.
- **Con `TinyAppEngine.Auth`:** si usa l'uno o l'altro, perché entrambi registrano lo schema `Bearer`.
- **Revoca:** un token resta valido fino alla scadenza anche dopo il logout in Keycloak; conviene una durata breve.

## Compatibilità

- **Framework:** .NET 10 (`net10.0`), ASP.NET Core 10.
- **Dipendenze:** `Microsoft.AspNetCore.Authentication.JwtBearer`.
- **Pacchetti AppEngine:** nessuno.

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
