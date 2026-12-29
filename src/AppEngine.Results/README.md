![AppEngine.Results](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner-results.png)

# TinyAppEngine.Results

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Integrazione di [OperationResults](https://github.com/marcominerva/OperationResults) di Marco Minerva con le minimal API. Fa parte di [AppEngine](https://github.com/AngeloDotNet/appengine).

## Funzionalità

- `AddApiResults()`: registra la mappatura tra motivo del fallimento e stato HTTP.
- `ToApiResponse(httpContext)`: converte `Result` e `Result<T>` in risposte HTTP; i fallimenti sono ProblemDetails.
- Il titolo è una chiave di traduzione: quella passata dall'applicazione, oppure quella predefinita di `ErrorKeys`.
- I messaggi delle eccezioni non escono mai nella risposta; l'eccezione viene registrata nei log.

| Situazione | Motivo (`FailureReasons`) | Stato |
|---|---|---|
| Richiesta malformata | `ClientError` | 400 |
| Errori di validazione | `ClientError` con `ValidationError` | 422 |
| Non autenticato / non autorizzato | `Unauthorized` / `Forbidden` | 401 / 403 |
| Risorsa inesistente | `ItemNotFound` | 404 |
| Conflitto | `Conflict` | 409 |
| Regola di business violata | `InvalidContent` | 422 |
| Errore generico o di infrastruttura | `GenericError`, `DatabaseError` | 500 |

## Installazione

Serve il **.NET 10 SDK**. Il pacchetto è sul feed privato BaGet: la configurazione di `nuget.config` è in [Installazione](https://github.com/AngeloDotNet/appengine/blob/main/docs/installazione.md).

```shell
dotnet add package TinyAppEngine.Results
```

La dipendenza `OperationResultTools` resta alla versione 1.x: la 2.x supporta solo .NET 11.

## Uso

```csharp
using AppEngine.Results;
using OperationResults;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApiResults();

var app = builder.Build();

app.MapGet("/status", (HttpContext http) => Result.Ok().ToApiResponse(http));
app.MapGet("/missing", (HttpContext http) => Result.Fail(FailureReasons.ItemNotFound).ToApiResponse(http));
app.MapGet("/duplicate", (HttpContext http) => Result.Fail(FailureReasons.Conflict, "ERROR_PERSON_ALREADY_EXISTS").ToApiResponse(http));

app.Run();
```

> [!WARNING]
> Usare `ToApiResponse`, non `ToResponse` o `CreateResponse` del pacchetto di base: quelli copiano i messaggi delle eccezioni nella risposta. Un messaggio passato a `Fail` esce così com'è: passare sempre una chiave, mai `exception.Message`.

## Sicurezza

- Il messaggio passato a `Fail` esce nella risposta così com'è: passare sempre una chiave di traduzione, mai `exception.Message` né dati inseriti dall'utente.
- Le eccezioni non escono mai nella risposta: vengono registrate nei log.

## Compatibilità

- **Framework:** .NET 10 (`net10.0`), ASP.NET Core 10.
- **Dipendenze:** `OperationResultTools` e `OperationResultTools.AspNetCore.Http` 1.0.39, fissate a `[1.0.39]` in `Directory.Packages.props`. La 2.x è solo per `net11.0`.
- **Pacchetti AppEngine:** nessuno.

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
