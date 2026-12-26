![AppEngine.Tools](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner-tools.png)

# TinyAppEngine.Tools

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Autenticazione per Web API ASP.NET Core. Fa parte di [AppEngine](https://github.com/AngeloDotNet/appengine).

## Funzionalità

- Autenticazione JWT Bearer: dalla versione 2.0 sta nel pacchetto [TinyAppEngine.Auth](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Auth/README.md).
- Schemi di sicurezza nel documento OpenAPI: autenticazione semplice e Keycloak.

La documentazione OpenAPI, Scalar, Swagger UI e il versionamento sono nel pacchetto [OpenApi](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.OpenApi/README.md). Risultati delle operazioni, convertitori JSON, localizzazione e gestione delle eccezioni sono nei pacchetti [Results](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Results/README.md), [Serialization](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Serialization/README.md), [Localization](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Localization/README.md) ed [Errors](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Errors/README.md).

## Installazione

Serve il **.NET 10 SDK**. Il pacchetto è sul feed privato BaGet: la configurazione di `nuget.config` è nel [README principale](https://github.com/AngeloDotNet/appengine#installazione).

```shell
dotnet add package TinyAppEngine.Tools
```

## Uso

```csharp
using AppEngine.Auth;
using AppEngine.OpenApi.DependencyInjection;
using AppEngine.OpenApi.Settings;
using AppEngine.Tools.DependencyInjection;
using AppEngine.Tools.Settings;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddSimpleAuthentication(builder.Configuration, "JwtSettings");
builder.Services.AddVersioningApi(["v1"], builder.Configuration, new OpenApiOptionSettings(), [], new KeyCloakSettings());

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapToolScalar(new ScalarSettings { Title = "La mia API" });
}

app.MapGet("/status", () => TypedResults.NoContent());

app.Run();
```

In questo esempio `/status` risponde `204`. `AddVersioningApi` con `KeyCloakSettings` aggiunge al documento OpenAPI gli schemi di autenticazione: il resto della configurazione OpenAPI è descritto nel [README di OpenApi](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.OpenApi/README.md).

## Autenticazione JWT

La configurazione si legge dalla sottosezione `JwtBearer` della sezione indicata:

```json
{
  "JwtSettings": {
    "DefaultScheme": "Bearer",
    "JwtBearer": {
      "Issuers": [ "https://issuer.example" ],
      "Audiences": [ "my-api" ],
      "ExpirationTime": "01:00:00"
    }
  }
}
```

La chiave di firma non va in `appsettings.json`: in sviluppo si usano gli User Secrets, in produzione le variabili d'ambiente.

```shell
dotnet user-secrets set "JwtSettings:JwtBearer:SecurityKey" "<chiave casuale di almeno 32 byte>"
```

Impostare sempre `Issuers` e `Audiences`: se mancano, emittente e destinatario non vengono controllati.

## Altri componenti

| Componente | Note |
|---|---|
| `AddSimpleAuthentication` su `OpenApiOptions` | Schema di autenticazione semplice nel documento OpenAPI |
| `AddKeyCloakAuthentication` su `OpenApiOptions` | Schema OAuth2 di Keycloak nel documento OpenAPI |

> [!IMPORTANT]
> Esporre OpenAPI, Scalar e Swagger UI solo in Development, come nell'esempio.

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
