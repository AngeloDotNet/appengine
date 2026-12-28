# Migrazione da AppEngine v1 a v2

La v2 divide le librerie in pacchetti più piccoli e introduce rotture volute. I pacchetti 1.x già pubblicati restano disponibili sul feed. Questa guida elenca i cambi di pacchetto, di namespace e di comportamento; il dettaglio di ogni modifica è nel [CHANGELOG](../CHANGELOG.md).

## Pacchetti

| v1 | v2 |
|---|---|
| `TinyAppEngine` | `TinyAppEngine` 2.0, ora metapacchetto: porta `Auth`, `EFCore`, `Errors`, `Localization`, `OpenApi`, `Results`, `Serialization`, `Tools` e `Validations` |
| `TinyAppEngine.EFCore` | `TinyAppEngine.EFCore` 2.0; repository e unit of work in `TinyAppEngine.EFCore.Repositories` e `TinyAppEngine.EFCore.UnitOfWork` (opzionali) |
| `TinyAppEngine.Tools` | `TinyAppEngine.Tools` 3.0 (solo schemi di sicurezza OpenAPI), più `Auth`, `OpenApi`, `Results`, `Errors`, `Serialization` e `Localization` |
| `TinyAppEngine.Validations` | `TinyAppEngine.Validations` |
| (nel core) `HttpContextEnricher` | `TinyAppEngine.Logging.Serilog` (opzionale) |

## Namespace e tipi spostati

| v1 | v2 | Pacchetto |
|---|---|---|
| `AppEngine.Logging` | `AppEngine.Logging.Serilog` | `Logging.Serilog` |
| `AppEngine.EFCore.Repositories` e `.Interfaces` | invariati | `EFCore.Repositories` |
| `AppEngine.EFCore.UoW` | `AppEngine.EFCore.UnitOfWork` | `EFCore.UnitOfWork` |
| `AppEngine.EFCore.UoW.Interfaces` | `AppEngine.EFCore.UnitOfWork.Interfaces` | `EFCore.UnitOfWork` |
| `AppEngine.EFCore.Common.PagedResult<T>` | rimosso: `PaginatedList<T>` di `OperationResultTools` | `EFCore` |
| `AppEngine.EFCore.Endpoints.Validations` | `AppEngine.Validations.FluentValidation` | `Validations` |
| `AppEngine.Tools.SimpleAuthentication` (JWT, claim, impostazioni) | `AppEngine.Auth`, `AppEngine.Auth.Abstractions`, `AppEngine.Auth.JwtBearer` | `Auth` |
| `AppEngine.Tools.Enums` | `AppEngine.OpenApi.Enums` | `OpenApi` |
| `AppEngine.Tools.Middleware` | `AppEngine.OpenApi.Middleware` | `OpenApi` |
| `AppEngine.Tools.OpenApi`, `.OpenApi.Options` | `AppEngine.OpenApi`, `AppEngine.OpenApi.Options` | `OpenApi` |
| `AppEngine.Tools.Settings` (`ApiDocs`, `OpenApi`, `Scalar`, `Swagger`, `AppSettings`) | `AppEngine.OpenApi.Settings` | `OpenApi` |
| `AppEngine.Tools.Settings.KeyCloakSettings` | invariato | `Tools` |
| `AppEngine.Tools.Versioning.Transformers` | `AppEngine.OpenApi.Versioning.Transformers` | `OpenApi` |
| `AppEngine.Tools.Extensions` (`OpenApiExtensions`, `OpenApiSchemaHelper`) | `AppEngine.OpenApi.Extensions` | `OpenApi` |
| `AppEngine.Tools.Extensions.StringExtensions` | rimosso: `AppEngine.Extensions` | `TinyAppEngine` |
| `AppEngine.Tools.ExceptionHandlers` e `AppEngine.Tools` (`ProblemDetails`, eccezioni) | `AppEngine.Errors` | `Errors` |
| `AppEngine.Tools` (`LocalizationExtensions`) | `AppEngine.Localization` | `Localization` |
| `AppEngine.Tools.TimeZoneService` e `.Interfaces` | `AppEngine.Localization` e `.Interfaces` | `Localization` |
| `AppEngine.Tools.Serialization` | `AppEngine.Serialization` | `Serialization` |
| `AppEngine.Tools.OperationResults` e `.AspNetCore.Http` | `OperationResults` (pacchetto `OperationResultTools`) con `AppEngine.Results` | `Results` |

## Modifiche al codice

### Risultati delle operazioni
La copia interna di `OperationResults` non esiste più. Si usano `Result` e `Result<T>` di `OperationResultTools`, si registra `AddApiResults()` e si converte con `ToApiResponse(httpContext)`. Non usare `ToResponse` o `CreateResponse` del pacchetto di base: riportano i messaggi delle eccezioni nella risposta. Dettagli nel [README di Results](../src/AppEngine.Results/README.md).

### Accesso ai dati
- `MapCrudEndpoints` riceve il tipo del `DbContext` come ultimo parametro generico.
- `GET /` degli endpoint CRUD è paginato (`pageNumber`, `pageSize`; predefinito 20, massimo 100) e risponde con `PaginatedList<T>`, non con un array.
- Il repository non salva: `AddAsync`, `AddRangeAsync`, `UpdateAsync`, `UpdateRangeAsync`, `DeleteAsync` e `DeleteRangeAsync` sono rimossi; `DeleteByIdAsync` diventa `RemoveByIdAsync`. Il salvataggio spetta al chiamante o alla unit of work.
- `AddPersistenceUoW` è sostituito da `AddPersistence` più `AddUnitOfWork<TDbContext>()`, da chiamare una sola volta.
- In `PaginatedList<T>`, `PageNumber` diventa `PageIndex` (da zero) e non ci sono `TotalPages` e `HasPreviousPage`.
- `ICurrentUserService` espone anche `UserId` e `IsAuthenticated`: chi lo implementa deve aggiungerli.

## Cambi di comportamento

Questi non sempre producono un errore di compilazione: vanno controllati.

| Area | Comportamento v2 |
|---|---|
| Versionamento | La versione è nel percorso (`/api/v1/...`), non più nella query string. |
| OpenAPI | Documento e interfaccia sono esposti solo in Development; si cambia con `OpenApi:Exposure`. |
| OpenAPI | La sezione `ApiDocs` è letta dalla configurazione; licenza e link predefiniti non ci sono più; gli esempi usano `examples` e `allowEmptyValue` non è generato. |
| JWT | Le impostazioni si validano all'avvio: una chiave HMAC corta (32 byte per `HS256`, 48 per `HS384`, 64 per `HS512`) o una configurazione incompleta impediscono l'avvio. Si accetta solo l'algoritmo configurato; token oltre 8192 byte o 64 claim sono rifiutati. |
| Validazione | La validazione fallita risponde `422` con il titolo `ERROR_VALIDATION`; negli endpoint CRUD `errors` è un oggetto per campo (`ErrorResponseFormat.List` per la lista). |
| Eccezioni | Tipo e messaggio escono solo in Development; le richieste annullate rispondono `499`; un JSON non valido nei convertitori produce `JsonException`. |
| Cancellazione logica | Vale anche per `SaveChanges`; i record cancellati rispondono `404` negli endpoint CRUD; i dati collegati al record sono conservati. |
| Date | `ShortDateConverter` e `UtcDateTimeConverter` usano la cultura invariante; `ToTimeOnly(zone)` restituisce l'ora nel fuso indicato. |
| Stringhe ed enum | `FirstCharToUpper` usa la cultura invariante; `ReplaceIgnoreCase` tratta il testo sostitutivo come letterale; `GetDescriptions` accetta enum non `int`. |
| Collezioni | Gli argomenti `null` producono `ArgumentNullException`; `Remove` su `List<T>` rimuove gli elementi che soddisfano il predicato. |
| Metapacchetto | In un namespace `AppEngine.*`, `Results` indica `AppEngine.Results`: per quello di ASP.NET Core serve il nome completo. |

## Da TinyAppEngine 2.x a 3.0

`CollectionExtensions.Chunk` e `CollectionExtensions.DistinctBy` sono rimossi: usare i metodi omonimi di LINQ (`using System.Linq;`, già attivo con gli using impliciti). Le chiamate sull'istanza, come `items.Chunk(10)`, non cambiano; quelle statiche (`CollectionExtensions.Chunk(items, 10)`) diventano `items.Chunk(10)`.
