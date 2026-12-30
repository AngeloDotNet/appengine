![AppEngine.Results](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner-results.png)

# TinyAppEngine.Results

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Converte i risultati di [TinyAppEngine.Results.Abstractions](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Results.Abstractions/README.md) in risposte HTTP, per le minimal API e per i controller MVC. Fa parte di [AppEngine](https://github.com/AngeloDotNet/appengine).

## Funzionalità

- `AddApiResults()`: registra la mappatura tra motivo del fallimento e stato HTTP.
- `ToApiResponse(httpContext)`: converte `Result` e `Result<T>` in risposte HTTP; i fallimenti sono ProblemDetails.
- `ToActionResult(httpContext)`: la stessa conversione per i controller MVC, con le impostazioni di MVC.
- In caso di successo: 200 con il contenuto, 204 senza, 201 con l'indirizzo se si passa il nome di una route; i contenuti file escono come file.
- Il titolo è una chiave di traduzione: quella passata dall'applicazione, oppure quella predefinita di `ErrorKeys`.
- I messaggi delle eccezioni non escono mai nella risposta; l'eccezione viene registrata nei log.

| Situazione | Motivo (`FailureReason`) | Stato |
|---|---|---|
| Richiesta malformata | `BadRequest` | 400 |
| Errori di validazione (`Result.Invalid`) | `Validation` | 422 |
| Regola di business violata | `BusinessRule` | 422 |
| Non autenticato / non autorizzato | `Unauthorized` / `Forbidden` | 401 / 403 |
| Risorsa inesistente | `NotFound` | 404 |
| Richiesta non accettabile | `NotAcceptable` | 406 |
| Tempo scaduto | `Timeout` | 408 |
| Conflitto | `Conflict` | 409 |
| File non supportato | `InvalidFile` | 415 |
| Servizio non disponibile | `ServiceUnavailable` | 503 |
| Errore generico o di infrastruttura | `Generic` | 500 |

Lo stato di ogni motivo e il formato degli errori di validazione si cambiano alla registrazione:

```csharp
builder.Services.AddApiResults(options =>
{
    options.StatusCodesMapping[FailureReason.BusinessRule] = StatusCodes.Status400BadRequest;
    options.ErrorResponseFormat = ErrorResponseFormat.List;
});
```

## Installazione

Serve il **.NET 10 SDK**. Il pacchetto è sul feed privato BaGet: la configurazione di `nuget.config` è in [Installazione](https://github.com/AngeloDotNet/appengine/blob/main/docs/installazione.md).

```shell
dotnet add package TinyAppEngine.Results
```

## Uso

```csharp
using AppEngine.Results;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApiResults();

var app = builder.Build();

app.MapGet("/status", (HttpContext http) => Result.Ok().ToApiResponse(http));
app.MapGet("/missing", (HttpContext http) => Result.Fail(FailureReason.NotFound).ToApiResponse(http));
app.MapGet("/duplicate", (HttpContext http) => Result.Fail(FailureReason.Conflict, "ERROR_PERSON_ALREADY_EXISTS").ToApiResponse(http));

app.Run();
```

## Controller MVC

Nei controller si usa `ToActionResult`, che accetta gli stessi argomenti di `ToApiResponse`:

```csharp
[ApiController]
[Route("people")]
public class PeopleController : ControllerBase
{
    [HttpGet("{id}")]
    public IActionResult Get(int id)
        => Result.Fail(FailureReason.NotFound, "ERROR_PERSON_NOT_FOUND").ToActionResult(HttpContext);
}
```

Stati, chiavi ed errori sono quelli delle minimal API. Le risposte le scrive MVC, quindi:

- valgono le opzioni JSON di `AddControllers().AddJsonOptions(...)`, i formattatori e i filtri sui risultati;
- un contenuto di tipo `string` esce come testo, come nel resto dei controller;
- con `ErrorResponseFormat.List` gli errori di validazione escono sempre in JSON, anche se il client chiede XML.

---

## Sicurezza

- La chiave e il dettaglio passati a `Fail` escono nella risposta così come sono: passare sempre una chiave di traduzione, mai `exception.Message` né dati inseriti dall'utente.
- Le eccezioni non escono mai nella risposta: vengono registrate nei log.

## Compatibilità

- **Framework:** .NET 10 (`net10.0`), ASP.NET Core 10.
- **Dipendenze:** nessuna libreria di terze parti.
- **Pacchetti AppEngine:** `TinyAppEngine.Results.Abstractions`.
- **Dalla 1.x:** la 2.0 non accetta più i risultati di `OperationResults`: cambiano namespace, motivi del fallimento (`FailureReason`) e nome delle opzioni (`ApiResultOptions`).

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
