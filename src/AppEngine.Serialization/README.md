![AppEngine.Serialization](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner-serialization.png)

# TinyAppEngine.Serialization

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Convertitori `System.Text.Json` e opzioni JSON per ASP.NET Core. Fa parte di [AppEngine](https://github.com/AngeloDotNet/appengine).

## Funzionalità

- `AddHttpJsonOptions()`: omette i valori predefiniti, scrive gli enum come stringhe e le date in UTC.
- `UtcDateTimeConverter`, `ShortDateConverter`, `TimeSpanTicksConverter`, `StringTrimmingConverter`.
- Le date si scrivono sempre nel calendario gregoriano, indipendentemente dalla cultura della richiesta.
- Un valore non valido produce `JsonException`, quindi le minimal API rispondono `400`.

| Convertitore | Lettura | Scrittura |
|---|---|---|
| `UtcDateTimeConverter` | data ISO 8601, convertita in UTC; senza offset è letta come UTC | UTC con suffisso `Z` |
| `ShortDateConverter` | stringa con una data, l'orario si scarta | `yyyy-MM-dd` |
| `TimeSpanTicksConverter` | numero di tick | numero di tick |
| `StringTrimmingConverter` | stringa senza spazi iniziali e finali | stringa senza spazi iniziali e finali |

`UtcDateTimeConverter` e `ShortDateConverter` accettano nel costruttore un formato diverso per la scrittura. `AddHttpJsonOptions()` registra solo `UtcDateTimeConverter`: gli altri si aggiungono alle proprie `JsonSerializerOptions`.

## Installazione

Serve il **.NET 10 SDK**. Il pacchetto è sul feed privato BaGet: la configurazione di `nuget.config` è in [Installazione](https://github.com/AngeloDotNet/appengine/blob/main/docs/installazione.md).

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

## Sicurezza

- `AddHttpJsonOptions()` imposta `UnsafeRelaxedJsonEscaping`: il JSON non va inserito in una pagina HTML senza codifica (vedi la nota sopra).
- I convertitori non sostituiscono la validazione: un valore ben formato va comunque validato, per esempio con `TinyAppEngine.Validations`.

## Compatibilità

- **Framework:** .NET 10 (`net10.0`), ASP.NET Core 10; usa `System.Text.Json` del framework.
- **Dipendenze:** nessuna oltre al framework.
- **Pacchetti AppEngine:** nessuno.

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
