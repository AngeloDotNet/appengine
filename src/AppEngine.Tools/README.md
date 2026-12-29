![AppEngine.Tools](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner-tools.png)

# TinyAppEngine.Tools

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Schemi di sicurezza per il documento OpenAPI di Web API ASP.NET Core: autenticazione semplice e Keycloak. Fa parte di [AppEngine](https://github.com/AngeloDotNet/appengine).

## Funzionalità

- Schema di autenticazione semplice nel documento OpenAPI (`AddSimpleAuthentication` su `OpenApiOptions`).
- Schema OAuth2 di Keycloak nel documento OpenAPI (`AddKeyCloakAuthentication` su `OpenApiOptions`).

I pacchetti correlati:

- Il JWT Bearer (configurazione, validazione e token) sta in [TinyAppEngine.Auth](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Auth/README.md).
- Documento OpenAPI, Scalar, Swagger UI e versionamento stanno in [TinyAppEngine.OpenApi](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.OpenApi/README.md).
- Risultati, convertitori JSON, localizzazione ed eccezioni stanno nei pacchetti [Results](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Results/README.md), [Serialization](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Serialization/README.md), [Localization](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Localization/README.md) ed [Errors](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Errors/README.md).

## Installazione

Serve il **.NET 10 SDK**. Il pacchetto è sul feed privato BaGet: la configurazione di `nuget.config` è in [Installazione](https://github.com/AngeloDotNet/appengine/blob/main/docs/installazione.md).

```shell
dotnet add package TinyAppEngine.Tools
```

## Uso

```csharp
using AppEngine.Auth;
using AppEngine.OpenApi.DependencyInjection;
using AppEngine.OpenApi.Options;
using AppEngine.Tools.DependencyInjection;
using AppEngine.Tools.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddSimpleAuthentication(builder.Configuration, "JwtSettings");
builder.Services.AddVersioningApi(["v1"], builder.Configuration, new OpenApiOptionSettings(), [], new KeyCloakSettings());

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();

// Il documento segue la chiave OpenApi:Exposure (Development di default, vedi TinyAppEngine.OpenApi).
app.MapOpenApiExposure();
app.MapToolScalar(new ScalarSettings { Title = "La mia API" });

app.MapGet("/status", () => TypedResults.NoContent());

app.Run();
```

In questo esempio `/status` risponde `204`. `AddVersioningApi` con `OpenApiOptionSettings` e `KeyCloakSettings` aggiunge al documento OpenAPI gli schemi di autenticazione scelti: il resto della configurazione OpenAPI è descritto nel [README di OpenApi](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.OpenApi/README.md).

### Schemi di autenticazione

Lo schema si attiva da `OpenApiOptionSettings`:

| Impostazione | Effetto |
|---|---|
| `AddSimpleAuthentication` | Aggiunge lo schema di autenticazione semplice, letto dalla sezione `SimpleAuthenticationSectionName` (default `JwtSettings`) |
| `AddKeyCloakAuthentication` | Aggiunge lo schema OAuth2 di Keycloak, con i valori di `KeyCloakSettings` |

`KeyCloakSettings.AddOpenApiKeyCloakSettings` legge la sezione `Keycloak`: per una chiave mancante resta il valore predefinito (`Name` = `OAuth2`, indirizzo e realm vuoti, nessuno scope).

```json
{
  "Keycloak": {
    "Name": "OAuth2",
    "BaseUrl": "https://sso.example.com",
    "Realm": "orders",
    "Scopes": { "openid": "Identità" }
  }
}
```

```csharp
var keycloak = KeyCloakSettings.AddOpenApiKeyCloakSettings(builder.Configuration);
var openApi = new OpenApiOptionSettings { AddKeyCloakAuthentication = true };

builder.Services.AddVersioningApi(["v1"], builder.Configuration, openApi, [], keycloak);
```

Con Keycloak attivo `BaseUrl` e `Realm` sono necessari. La stessa sezione può contenere anche le chiavi di [TinyAppEngine.Auth.Keycloak](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Auth.Keycloak/README.md), il pacchetto che valida i token.

Il pacchetto espone anche `ConfigureAndGet<T>(configuration, sectionName)`, che associa una sezione alle opzioni e restituisce subito i valori. Le opzioni si validano all'avvio: un `IValidateOptions<T>` registrato blocca l'applicazione con un valore non valido.

Lo schema descrive il documento: non valida i token. La validazione è in [TinyAppEngine.Auth](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Auth/README.md).

> [!IMPORTANT]
> Esporre OpenAPI, Scalar e Swagger UI solo in Development, come nell'esempio.

## Sicurezza

- Gli schemi descrivono l'autenticazione nel documento OpenAPI: non proteggono gli endpoint e non validano i token. La protezione è `RequireAuthorization()` con la validazione JWT del pacchetto Auth.
- Il documento descrive tutta l'API: va esposto solo in Development, come negli esempi.

## Compatibilità

- **Framework:** .NET 10 (`net10.0`), ASP.NET Core 10.
- **Pacchetti AppEngine:** `TinyAppEngine.Auth` e `TinyAppEngine.OpenApi`, installati insieme a questo pacchetto.
- **Dipendenze:** quelle dei due pacchetti sopra, nelle versioni fissate in `Directory.Packages.props`.

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
