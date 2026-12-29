![AppEngine.Localization](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner-localization.png)

# TinyAppEngine.Localization

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Localizzazione delle richieste e fuso orario del client per ASP.NET Core. Fa parte di [AppEngine](https://github.com/AngeloDotNet/appengine).

## Funzionalità

- `AddRequestLocalization(...)`: culture supportate; la prima è quella predefinita.
- `TimeZoneService`: fuso orario IANA (per esempio `Europe/Rome`) dall'intestazione `x-time-zone`, risolto una volta per richiesta. Gli identificativi di Windows, gli scostamenti come `+01:00` e i valori non validi non danno errore: il fuso orario resta UTC.
- `ClientTimeProvider`: `TimeProvider` con il fuso orario del client (UTC se manca) e un orologio sostituibile nei test.
- `AddClientTimeZone()`: registra `ITimeZoneService`, `ClientTimeProvider` e l'accesso al contesto HTTP. Le registrazioni già presenti restano.

## Installazione

Serve il **.NET 10 SDK**. Il pacchetto è sul feed privato BaGet: la configurazione di `nuget.config` è in [Installazione](https://github.com/AngeloDotNet/appengine/blob/main/docs/installazione.md).

```shell
dotnet add package TinyAppEngine.Localization
```

## Uso

```csharp
using AppEngine.Localization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRequestLocalization("it", "en");
builder.Services.AddClientTimeZone();

var app = builder.Build();

app.UseRequestLocalization();
app.MapGet("/now", (ClientTimeProvider clock) => clock.GetLocalNow());

app.Run();
```

> [!IMPORTANT]
> Registrare `ClientTimeProvider` con il proprio tipo, non come `TimeProvider`: riceve un `TimeProvider` nel costruttore.

Per leggere il fuso orario direttamente si usa `ITimeZoneService`:

```csharp
using AppEngine.Localization.Interfaces;

app.MapGet("/zone", (ITimeZoneService zones) => zones.GetTimeZone()?.Id ?? "UTC");
```

Per cambiare l'ordine o l'elenco dei provider della cultura (query, cookie, `Accept-Language`) si usa la seconda forma:

```csharp
builder.Services.AddRequestLocalization(["it", "en"], providers => providers.RemoveAt(1)); // toglie il cookie
```

## Sicurezza

- L'intestazione `x-time-zone` la invia il client: il fuso orario serve a mostrare date e orari, mai per decisioni di accesso o di sicurezza.
- Il valore è limitato a 64 caratteri e non accetta `..`. Un valore non valido non produce errore: il fuso orario resta UTC.

## Compatibilità

- **Framework:** .NET 10 (`net10.0`), ASP.NET Core 10.
- **Dipendenze:** nessuna oltre al framework; non dipende da altri pacchetti AppEngine.
- **Fusi orari:** gli ID disponibili dipendono dal sistema operativo e dai dati di fuso orario installati (`TimeZoneInfo` di .NET).

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
