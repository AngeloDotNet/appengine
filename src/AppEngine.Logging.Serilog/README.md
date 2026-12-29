![AppEngine.Logging.Serilog](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner-logging-serilog.png)

# TinyAppEngine.Logging.Serilog

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Arricchimento opzionale dei log [Serilog](https://serilog.net/) per ASP.NET Core. Aggiunge a ogni evento i dati della richiesta HTTP corrente.

## Funzionalità

`HttpContextEnricher` (namespace `AppEngine.Logging.Serilog`) aggiunge agli eventi le proprietà:

- `LevelNumber`: il livello del log come numero;
- `IsHttp`: `true` quando l'evento avviene durante una richiesta HTTP;
- `UserName`: il nome dell'utente autenticato, quando presente;
- `User-Agent`: lo user agent della richiesta, quando presente.

In `UserName` e `User-Agent` i caratteri CR e LF sono sostituiti con le sequenze visibili `\r` e `\n`, così un valore della richiesta non può aggiungere righe ai log.

Richiede `AddHttpContextAccessor()`.

## Installazione

Serve il **.NET 10 SDK**. Il pacchetto è sul feed privato BaGet: la configurazione di `nuget.config` è in [Installazione](https://github.com/AngeloDotNet/appengine/blob/main/docs/installazione.md).

```bash
dotnet add package TinyAppEngine.Logging.Serilog
```

## Uso

```csharp
using AppEngine.Logging.Serilog;
using Serilog;

builder.Services.AddHttpContextAccessor();
builder.Host.UseSerilog((context, services, configuration) => configuration
    .Enrich.With(new HttpContextEnricher(services.GetRequiredService<IHttpContextAccessor>()))
    .WriteTo.Console());
```

> [!NOTE]
> `UserName` è un dato personale: valutare se conservarlo nei log.

## Sicurezza

- `UserName` è un dato personale: conservarlo nei log solo se serve, con tempi di conservazione definiti.
- `User-Agent` arriva dal client: è un dato non fidato, anche dopo la sostituzione di CR e LF.

## Note e limiti

- Il pacchetto è opzionale: `TinyAppEngine` non dipende più da Serilog. Chi usava `AppEngine.Logging.HttpContextEnricher` deve aggiungere questo pacchetto e cambiare il namespace in `AppEngine.Logging.Serilog`.

## Compatibilità

- **Framework:** .NET 10 (`net10.0`), ASP.NET Core 10.
- **Dipendenze:** `Serilog.AspNetCore` 10.0.0, fissata in `Directory.Packages.props`.
- **Pacchetti AppEngine:** nessuno.

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
