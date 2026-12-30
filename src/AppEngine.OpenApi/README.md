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

Serve il **.NET 10 SDK**. Il pacchetto è sul feed privato BaGet: la configurazione di `nuget.config` è in [Installazione](https://github.com/AngeloDotNet/appengine/blob/main/docs/installazione.md).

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

| Chiave di `ApiDocs` | Predefinito |
|---|---|
| `TitleInfoApiVersion` | `API` |
| `TextInfoApiVersion` | vuoto |
| `TextApiDeprecated` | ` This API version has been deprecated.` |
| `EnabledExternalDocs`, `ExternalDocsText`, `ExternalDocsUri` | `true`, vuoto, nessuno |
| `EnabledLicense`, `LicenseText`, `LicenseUri` | `true`, vuoto, nessuno |

### Personalizzazioni del documento

Si attivano con `OpenApiOptionSettings`, il terzo parametro di `AddVersioningApi`:

| Proprietà | Predefinito | Effetto |
|---|---|---|
| `RemoveServerList` | `true` | Toglie l'elenco dei server |
| `AddDefaultProblemDetailsResponse` | `true` | Aggiunge la risposta di errore predefinita |
| `AddAcceptLanguageHeader` | `false` | Intestazione `Accept-Language` su ogni operazione |
| `AddOperationParameters` | `false` | Aggiunge i parametri comuni registrati con `AddOpenApiOperationParameters` |
| `WriteNumberAsString` | `false` | Descrive i numeri secondo `JsonNumberHandling` |
| `DescribeAllParametersInCamelCase` | `false` | Parametri di query in camel case |
| `AddTimeExamples` | `false` | Esempi per `TimeSpan` e `TimeOnly` |

`AddSimpleAuthentication`, `AddKeyCloakAuthentication` e `SimpleAuthenticationSectionName` hanno effetto solo con il pacchetto [Tools](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Tools/README.md).

```csharp
using AppEngine.OpenApi.Extensions;
using Microsoft.OpenApi;

builder.Services.AddOpenApiOperationParameters(options =>
    options.Parameters.Add(new OpenApiParameter { Name = "X-Correlation-Id", In = ParameterLocation.Header }));
```

### Versioni deprecate e sunset

Il quarto parametro di `AddVersioningApi` è l'elenco delle politiche di sunset (`[]` se non servono):

```csharp
List<ApiPoliciesSettings> policies =
[
    new()
    {
        MajorVersion = 1,
        EffectiveDate = new DateTimeOffset(2027, 6, 30, 0, 0, 0, TimeSpan.Zero),
        Link = "https://docs.example.test/api/v1",
        Title = "Ritiro della versione 1"
    }
];

builder.Services.AddVersioningApi(["v1", "v2"], builder.Configuration, new OpenApiOptionSettings(), policies);
```

`EffectiveDate` e `Link` sono facoltativi: se non sono impostati, il documento non riporta data né collegamento.

La versione si legge dal segmento del percorso (`/api/v1/...`).

### Scalar e Swagger UI

`ScalarSettings` imposta `Title`, `Theme`, `DarkMode`, `ShowSidebar`, `ShowDeveloperToolsVisibility`, `Target` e `Client`.

| Chiave di `SwaggerSettings` | Significato |
|---|---|
| `RequireAuthentication` | Chiede le credenziali base |
| `UserName`, `Password` | Credenziali richieste |
| `UseKeyCloakAuth`, `KeyCloakClientId` | Login con Keycloak (PKCE) da Swagger UI |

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

## Sicurezza

- Il documento OpenAPI, Scalar e Swagger UI vanno mappati solo in Development: in produzione non vanno esposti.
- Con `RequireAuthentication` la password di Swagger UI va in una variabile d'ambiente (`SwaggerSettings__Password`), mai nel file di configurazione del repository.
- Con `UseKeyCloakAuth` Swagger UI usa il flusso PKCE per il login.

## Compatibilità

- **Framework:** .NET 10 (`net10.0`), ASP.NET Core 10.
- **Dipendenze:** `Microsoft.AspNetCore.OpenApi` 10.0.16; versioning con `Asp.Versioning.Http` e `Asp.Versioning.OpenApi` 10.2.3 e `Asp.Versioning.Mvc.ApiExplorer` 10.2.1; `Scalar.AspNetCore` 3.6.0; `Swashbuckle.AspNetCore.SwaggerUI` 11.0.1. Versioni fissate in `Directory.Packages.props`.
- **Pacchetti AppEngine:** nessuno. Lo usa `TinyAppEngine.Tools`.

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
