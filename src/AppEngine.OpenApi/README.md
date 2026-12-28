![AppEngine.OpenApi](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner-openapi.png)

# TinyAppEngine.OpenApi

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Documentazione OpenAPI per Web API ASP.NET Core: un documento per ogni versione dell'API, interfaccia Scalar o Swagger UI, API versioning e personalizzazioni del documento. Fa parte di [AppEngine](https://github.com/AngeloDotNet/appengine).

## Funzionalità

- Un documento OpenAPI per ogni versione (`/openapi/v1.json`), con il versionamento nel path.
- Interfaccia Scalar o Swagger UI, mappate solo se servono.
- Personalizzazioni attivabili dalle impostazioni: rimozione della lista dei server, intestazione `Accept-Language`, risposta di errore predefinita, parametri comuni, numeri come stringhe, parametri in camel case ed esempi per `TimeSpan` e `TimeOnly`.
- Titolo, versione e informazioni di contatto configurabili nella sezione `ApiDocs`.
- Protezione con credenziali base per Swagger UI.

Gli schemi di autenticazione (semplice e Keycloak) nel documento OpenAPI stanno nel pacchetto [Tools](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Tools/README.md). Il JWT Bearer sta nel pacchetto [Auth](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Auth/README.md).

## Installazione

Serve il **.NET 10 SDK**. Il pacchetto è sul feed privato BaGet: la configurazione di `nuget.config` è nel [README principale](https://github.com/AngeloDotNet/appengine#installazione).

```shell
dotnet add package TinyAppEngine.OpenApi
```

## Uso

```csharp
using AppEngine.OpenApi.DependencyInjection;
using AppEngine.OpenApi.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddVersioningApi(["v1"], builder.Configuration, new OpenApiOptionSettings(), []);

var app = builder.Build();

// Il documento segue la chiave OpenApi:Exposure (vedi Configurazione).
app.MapOpenApiExposure();
app.MapToolScalar(new ScalarSettings { Title = "La mia API" });

app.MapGet("/status", () => TypedResults.NoContent());

app.Run();
```

Per Swagger UI si usa `MapToolSwaggerUI`, con le impostazioni della sezione `SwaggerSettings`:

```csharp
using AppEngine.OpenApi.DependencyInjection;
using AppEngine.OpenApi.Middleware;
using AppEngine.OpenApi.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddVersioningApi(["v1"], builder.Configuration, new OpenApiOptionSettings(), []);
builder.Services.Configure<SwaggerSettings>(builder.Configuration.GetSection("SwaggerSettings"));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    var swaggerSettings = builder.Configuration.GetSection("SwaggerSettings").Get<SwaggerSettings>() ?? new SwaggerSettings();

    if (swaggerSettings.RequireAuthentication)
    {
        app.UseMiddleware<SwaggerBasicAuthenticationMiddleware>();
    }

    app.MapOpenApi("/openapi/{documentName}.json");
    app.MapToolSwaggerUI(new AppSettings { ApiVersions = ["v1"] }, swaggerSettings);
}

app.Run();
```

Con `RequireAuthentication` attivo (con `MapDocumentationTool` basta che lo sia nell’argomento o nelle opzioni registrate), Swagger UI chiede utente e password (`UserName` e `Password`) e senza credenziali risponde `401`. Se utente o password sono vuoti, l’applicazione non si avvia. Il middleware va registrato prima di `MapToolSwaggerUI`, come sopra. Con `MapDocumentationTool` il middleware è registrato dal metodo, che usa le credenziali ricevute o, se mancano, quelle di `Configure<SwaggerSettings>`.

## Configurazione

Il titolo e le informazioni del documento si leggono dalla sezione `ApiDocs`, associata automaticamente a `ApiDocsSettings`:

```json
{
  "ApiDocs": {
    "TitleInfoApiVersion": "Orders API",
    "TextInfoApiVersion": "Gestione degli ordini."
  }
}
```

Le personalizzazioni si attivano con `OpenApiOptionSettings`, per esempio `AddAcceptLanguageHeader` o `AddTimeExamples`.

### Esposizione del documento

La chiave `OpenApi:Exposure` decide dove sono esposti il documento OpenAPI e la UI (Scalar o Swagger UI):

| Valore | Effetto |
|---|---|
| `Development` (default) | Documento e UI solo nell'ambiente Development. |
| `None` | Nessun documento né UI: lo schema si genera solo in fase di build. |
| `Authenticated` | Documento e UI in ogni ambiente; il documento richiede la policy di autorizzazione predefinita. La pagina della UI resta raggiungibile, ma non carica lo schema senza autenticazione. |

```json
{
  "OpenApi": {
    "Exposure": "Development"
  }
}
```

Un valore sconosciuto impedisce l'avvio dell'applicazione.

> [!IMPORTANT]
> Con `Authenticated` il documento richiede la policy predefinita: l'applicazione deve avere uno schema di autenticazione configurato (per esempio `AddSimpleAuthentication` o Keycloak).

## Compatibilità

- **Framework:** .NET 10 (`net10.0`), ASP.NET Core 10.
- **Dipendenze:** `Microsoft.AspNetCore.OpenApi` 10.0.16; versioning con `Asp.Versioning.Http` e `Asp.Versioning.OpenApi` 10.2.3 e `Asp.Versioning.Mvc.ApiExplorer` 10.2.1; `Scalar.AspNetCore` 3.6.0; `Swashbuckle.AspNetCore.SwaggerUI` 11.0.1. Versioni fissate in `Directory.Packages.props`.
- **Pacchetti AppEngine:** nessuno. Lo usa `TinyAppEngine.Tools`.

## Sicurezza

- Il documento OpenAPI, Scalar e Swagger UI vanno mappati solo in Development: in produzione non vanno esposti.
- Con `RequireAuthentication` la password di Swagger UI va in una variabile d'ambiente (`SwaggerSettings__Password`), mai nel file di configurazione del repository.
- Con `UseKeyCloakAuth` Swagger UI usa il flusso PKCE per il login.

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
