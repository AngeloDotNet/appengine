![AppEngine.Localization](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner-localization.png)

# TinyAppEngine.Localization

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Localizzazione delle richieste e fuso orario del client per ASP.NET Core. Fa parte di [AppEngine](https://github.com/AngeloDotNet/appengine).

## Funzionalità

- `AddRequestLocalization(...)`: culture supportate; la prima è quella predefinita.
- `TimeZoneService`: fuso orario IANA o Windows dall'intestazione `x-time-zone`, risolto una volta per richiesta. Gli scostamenti come `+01:00` e i valori non validi vengono rifiutati.
- `ClientTimeProvider`: `TimeProvider` con il fuso orario del client (UTC se manca) e un orologio sostituibile nei test.

## Installazione

Serve il **.NET 10 SDK**. Il pacchetto è sul feed privato BaGet: la configurazione di `nuget.config` è nel [README principale](https://github.com/AngeloDotNet/appengine#installazione).

```shell
dotnet add package TinyAppEngine.Localization
```

## Uso

```csharp
using AppEngine.Localization;
using AppEngine.Localization.Interfaces;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRequestLocalization("it", "en");
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITimeZoneService, TimeZoneService>();
builder.Services.AddScoped<ClientTimeProvider>();

var app = builder.Build();

app.UseRequestLocalization();
app.MapGet("/now", (ClientTimeProvider clock) => clock.GetLocalNow());

app.Run();
```

> [!IMPORTANT]
> Registrare `ClientTimeProvider` con il proprio tipo, non come `TimeProvider`: riceve un `TimeProvider` nel costruttore.

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
