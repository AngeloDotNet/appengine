![AppEngine.Serialization](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner-serialization.png)

# TinyAppEngine.Serialization

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Convertitori `System.Text.Json` e opzioni JSON per ASP.NET Core. Fa parte di [AppEngine](https://github.com/AngeloDotNet/appengine).

## Funzionalità

- `AddHttpJsonOptions()`: omette i valori predefiniti, scrive gli enum come stringhe e le date in UTC.
- `UtcDateTimeConverter`, `ShortDateConverter`, `TimeSpanTicksConverter`, `StringTrimmingConverter`.
- Un valore non valido produce `JsonException`, quindi le minimal API rispondono `400`.

## Installazione

Serve il **.NET 10 SDK**. Il pacchetto è sul feed privato BaGet: la configurazione di `nuget.config` è nel [README principale](https://github.com/AngeloDotNet/appengine#installazione).

```shell
dotnet add package TinyAppEngine.Serialization
```

## Uso

```csharp
using System.Text.Json;
using AppEngine.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpJsonOptions();

var app = builder.Build();

var options = new JsonSerializerOptions { Converters = { new ShortDateConverter(), new StringTrimmingConverter() } };
app.MapGet("/today", () => Results.Json(DateTime.Today, options));

app.Run();
```

> [!NOTE]
> `AddHttpJsonOptions()` imposta `JavaScriptEncoder.UnsafeRelaxedJsonEscaping`: il JSON non va inserito direttamente in una pagina HTML.

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
