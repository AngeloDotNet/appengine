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
using AppEngine.OpenApi.Settings;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddVersioningApi(["v1"], builder.Configuration, new OpenApiOptionSettings(), []);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi("/openapi/{documentName}.json");
    app.MapToolScalar(new ScalarSettings { Title = "La mia API" });
}

app.MapGet("/status", () => TypedResults.NoContent());

app.Run();
```

Per Swagger UI si usa `MapToolSwaggerUI` con `SwaggerSettings`.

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

> [!IMPORTANT]
> Esporre il documento OpenAPI, Scalar e Swagger UI solo in Development, come nell'esempio.

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
