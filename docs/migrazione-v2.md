# Migrazione da AppEngine v1 a v2

La v2 divide le librerie in pacchetti più piccoli e introduce rotture volute. I pacchetti 1.x già pubblicati restano disponibili sul feed. Questa guida elenca i cambi di pacchetto, di namespace e di comportamento; il dettaglio di ogni modifica è nel [CHANGELOG](../CHANGELOG.md). Namespace e versioni sono quelli attuali (`TinyAppEngine` 6.0).

## Pacchetti

| v1 | v2 |
|---|---|
| `TinyAppEngine` | `TinyAppEngine` 6.0, ora metapacchetto: porta `Auth`, `EFCore`, `Errors`, `Localization`, `OpenApi`, `Results`, `Results.Abstractions`, `Security`, `Serialization`, `Tools` e `Validations` |
| `TinyAppEngine.EFCore` | `TinyAppEngine.EFCore` 5.0; repository e unit of work in `TinyAppEngine.EFCore.Repositories` e `TinyAppEngine.EFCore.UnitOfWork` (opzionali) |
| `TinyAppEngine.Tools` | `TinyAppEngine.Tools` 4.0 (solo schemi di sicurezza OpenAPI), più `Auth`, `OpenApi`, `Results`, `Errors`, `Serialization` e `Localization` |
| `TinyAppEngine.Validations` | `TinyAppEngine.Validations` |
| (nel core) `HttpContextEnricher` | `TinyAppEngine.Logging.Serilog` (opzionale) |

## Namespace e tipi spostati

| v1 | v2 | Pacchetto |
|---|---|---|
| `AppEngine.Logging` | `AppEngine.Logging.Serilog` | `Logging.Serilog` |
| `AppEngine.EFCore.Repositories` e `.Interfaces` | invariati | `EFCore.Repositories` |
| `AppEngine.EFCore.UoW` | `AppEngine.EFCore.UnitOfWork` | `EFCore.UnitOfWork` |
| `AppEngine.EFCore.UoW.Interfaces` | `AppEngine.EFCore.UnitOfWork.Interfaces` | `EFCore.UnitOfWork` |
| `AppEngine.EFCore.Common.PagedResult<T>` | rimosso: `AppEngine.Results.PaginatedList<T>` di `Results.Abstractions` | `EFCore` |
| `AppEngine.EFCore.Endpoints.Validations` | `AppEngine.Validations.FluentValidation` | `Validations` |
| `AppEngine.Tools.SimpleAuthentication` (JWT, claim, impostazioni) | `AppEngine.Auth`, `.Auth.Abstractions`, `.Auth.Interfaces`, `.Auth.JwtBearer`, `.Auth.Options` | `Auth` |
| `AppEngine.Tools.Enums` | `AppEngine.OpenApi.Enums` | `OpenApi` |
| `AppEngine.Tools.Middleware` | `AppEngine.OpenApi.Middleware` | `OpenApi` |
| `AppEngine.Tools.OpenApi`, `.OpenApi.Options` | `AppEngine.OpenApi`, `AppEngine.OpenApi.Options` | `OpenApi` |
| `AppEngine.Tools.Settings` (`ApiDocs`, `OpenApi`, `Scalar`, `Swagger`, `AppSettings`) | `AppEngine.OpenApi.Options` | `OpenApi` |
| `AppEngine.Tools.Settings.KeyCloakSettings` | `AppEngine.Tools.Options` | `Tools` |
| `AppEngine.Tools.Versioning.Transformers` | `AppEngine.OpenApi.Versioning.Transformers` | `OpenApi` |
| `AppEngine.Tools.Extensions` (`OpenApiExtensions`, `OpenApiSchemaHelper`) | `AppEngine.OpenApi.Extensions` | `OpenApi` |
| `AppEngine.Tools.Extensions.StringExtensions` | rimosso: `AppEngine.Extensions` | `TinyAppEngine` |
| `AppEngine.Tools.ExceptionHandlers` e `AppEngine.Tools` (`ProblemDetails`, eccezioni) | `AppEngine.Errors` | `Errors` |
| `AppEngine.Tools` (`LocalizationExtensions`) | `AppEngine.Localization` | `Localization` |
| `AppEngine.Tools.TimeZoneService` e `.Interfaces` | `AppEngine.Localization` e `.Interfaces` | `Localization` |
| `AppEngine.Tools.Serialization` | `AppEngine.Serialization` | `Serialization` |
| `AppEngine.Tools.OperationResults` e `.AspNetCore.Http` | `AppEngine.Results` | `Results.Abstractions` e `Results` |
| `AppEngine.EFCore.Entities.Interfaces` e `AppEngine.EFCore.Services.Interfaces` | `AppEngine.EFCore.Interfaces` | `EFCore` |
| `AppEngine.Routing` (solo `IEndpointRouteHandlerBuilder`) | `AppEngine.Interfaces` | `TinyAppEngine` |
| `AppEngine.Validations.Validation` (solo `ValidationOptions`) | `AppEngine.Validations.Options` | `Validations` |
| `AppEngine.Versioning.Options` (`ApiPoliciesSettings`) | `AppEngine.OpenApi.Options` | `OpenApi` |
| `AppEngine.Tools.DependencyInjection` (OpenAPI, Scalar, Swagger UI, versionamento) | `AppEngine.OpenApi.DependencyInjection`; in `Tools` resta `AddVersioningApi` con `KeyCloakSettings` | `OpenApi`, `Tools` |

## Modifiche al codice

### Risultati delle operazioni
La copia interna di `OperationResults` non esiste più. Si usano `Result` e `Result<T>` di `TinyAppEngine.Results.Abstractions`, si registra `AddApiResults()` e si converte con `ToApiResponse(httpContext)` (minimal API) o `ToActionResult(HttpContext)` (controller). Dettagli nel [README di Results](../src/AppEngine.Results/README.md).

### Accesso ai dati
- `MapCrudEndpoints` riceve il tipo del `DbContext` come ultimo parametro generico.
- `GET /` degli endpoint CRUD è paginato (`pageNumber`, `pageSize`; predefinito 20, massimo 100) e risponde con `PaginatedList<T>`, non con un array.
- Il repository non salva: `AddAsync`, `AddRangeAsync`, `UpdateAsync`, `UpdateRangeAsync`, `DeleteAsync` e `DeleteRangeAsync` sono rimossi; `DeleteByIdAsync` diventa `RemoveByIdAsync`. Il salvataggio spetta al chiamante o alla unit of work.
- `AddPersistenceUoW` è sostituito da `AddPersistence` più `AddUnitOfWork<TDbContext>()`, da chiamare una sola volta.
- In `PaginatedList<T>`, `PageNumber` parte da 1 e non ci sono `TotalPages` e `HasPreviousPage`.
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
| CRUD | `MapCrudEndpoints` genera un errore all’avvio se l’entità non ha una chiave singola del tipo `TKey` (per esempio una chiave composta); il `DbContext` deve potersi creare fuori da una richiesta HTTP (`EFCore` 4.0). |
| CRUD | La `POST` risponde `422` (`ERROR_KEY_NOT_ALLOWED`) se il testo della chiave è vuoto, è `.` o `..` oppure contiene `/`, anche quando la genera un value generator: la risorsa non sarebbe raggiungibile da `/{id}` (`EFCore` 4.0). |
| Utente corrente | `AddInterceptors` non sostituisce più un `ICurrentUserService` già registrato: i campi di audit usano quello dell’applicazione (`EFCore` 4.0). |
| Unit of work | `IUnitOfWork` ha il nuovo membro `ExecuteInTransactionAsync`: chi implementa l’interfaccia a mano deve aggiungerlo (`EFCore.UnitOfWork` 4.0). |
| Concorrenza | Con un token di concorrenza nel modello il CRUD onora `If-Match` (`412`) e un salvataggio sovrapposto risponde `409` anziché `500`; senza token un `If-Match` diverso da `*` riceve `412` (`EFCore` 4.0). |
| Multi-tenancy | Solo se la si attiva: `TenantId` diventa un token di concorrenza. Lo schema non cambia, ma lo snapshot delle migrazioni sì (`EFCore` 4.0). |
| Date | `ShortDateConverter` e `UtcDateTimeConverter` usano la cultura invariante; `ToTimeOnly(zone)` restituisce l'ora nel fuso indicato. |
| Stringhe ed enum | `FirstCharToUpper` usa la cultura invariante; `ReplaceIgnoreCase` tratta il testo sostitutivo come letterale; `GetDescriptions` accetta enum non `int`. |
| Collezioni | Gli argomenti `null` producono `ArgumentNullException`; `Remove` su `List<T>` rimuove gli elementi che soddisfano il predicato. |
| Metapacchetto | In un namespace `AppEngine.*`, `Results` indica `AppEngine.Results`: per quello di ASP.NET Core serve il nome completo. |

## Fuso orario, orologio e validazione all'avvio

- `x-time-zone` accetta solo identificativi IANA: un identificativo di Windows come `W. Europe Standard Time` non è più riconosciuto e il fuso resta UTC. Il client deve inviare, per esempio, `Europe/Rome`.
- I valori di `ApiDocs` non leggibili e gli errori dei validatori sulle opzioni di `ConfigureAndGet` ora impediscono l'avvio.

Versione interessata: `Localization` 3.0.

## Da TinyAppEngine 2.x a 3.0

`CollectionExtensions.Chunk` e `CollectionExtensions.DistinctBy` sono rimossi: usare i metodi omonimi di LINQ (`using System.Linq;`, già attivo con gli using impliciti). Le chiamate sull'istanza, come `items.Chunk(10)`, non cambiano; quelle statiche (`CollectionExtensions.Chunk(items, 10)`) diventano `items.Chunk(10)`.

La versione 3.0 riordina anche cartelle e namespace. Chi usa una versione 2.x aggiorna gli `using`:

| Prima | Dopo |
|---|---|
| `AppEngine.Auth.JwtBearer.Interfaces` | `AppEngine.Auth.Interfaces` |
| `AppEngine.Auth.JwtBearer.Settings` | `AppEngine.Auth.Options` |
| `AppEngine.EFCore.Entities.Interfaces` e `AppEngine.EFCore.Services.Interfaces` | `AppEngine.EFCore.Interfaces` |
| `AppEngine.OpenApi.Settings` (classi di impostazioni) | `AppEngine.OpenApi.Options` |
| `AppEngine.Versioning.Options` (`ApiPoliciesSettings`) | `AppEngine.OpenApi.Options` |
| `AppEngine.Tools.Settings` | `AppEngine.Tools.Options` |
| `AppEngine.Validations.Validation` (solo `ValidationOptions`) | `AppEngine.Validations.Options` |
| `AppEngine.Routing` (solo `IEndpointRouteHandlerBuilder`) | `AppEngine.Interfaces` |

`OpenApiExposureResolver` resta in `AppEngine.OpenApi.Settings`.

Inoltre le classi pubbliche non pensate per essere estese sono `sealed`: chi ne eredita deve usare la composizione. Sono interceptor, servizi dell'utente corrente e del fuso orario, `ClientTimeProvider`, `UnitOfWork`, transformer OpenAPI, middleware di Swagger, convertitori JSON, classi di impostazioni e opzioni, `JwtBearerValidationResult` ed enricher Serilog. Restano estensibili `Repository` e `JwtBearerService`.

Versioni dei pacchetti interessati: `Auth` 2.0, `EFCore` 3.0, `EFCore.UnitOfWork` 3.0, `Localization` 2.0, `Logging.Serilog` 2.0, `OpenApi` 2.0, `Serialization` 2.0, `Tools` 4.0 e `Validations` 2.0.

## Da TinyAppEngine.Auth 2.x a 3.0

`JwtBearerSettings.ExpirationTime` è obbligatorio e maggiore di zero: senza, `AddSimpleAuthentication` lancia `OptionsValidationException` e l'applicazione non si avvia. Prima venivano emessi token con scadenza nell'anno 9999. Aggiungere la durata alla configurazione, per esempio `"ExpirationTime": "00:15:00"`. Chi costruisce `JwtBearerService` a mano senza durata riceve `InvalidOperationException` da `CreateTokenAsync`, salvo che passi la scadenza.

I token già emessi senza scadenza restano validi: per invalidarli va sostituita la chiave di firma.

## Da TinyAppEngine.OpenApi 2.x a 3.0

Con `SwaggerSettings.RequireAuthentication` attivo, `UserName` e `Password` sono obbligatori: se mancano, `MapDocumentationTool` e `SwaggerBasicAuthenticationMiddleware` lanciano `InvalidOperationException` e l’applicazione non si avvia. Prima Swagger UI restava accessibile a tutti. Aggiungere le credenziali (la password in `SwaggerSettings__Password`) o disattivare `RequireAuthentication`.

## Da TinyAppEngine.Tools 4.x a 5.0 e da TinyAppEngine 3.x a 4.0

I due pacchetti dipendono da `Auth` 3.0 e `OpenApi` 3.0 e ne ereditano le rotture descritte sopra: `ExpirationTime` obbligatorio e, con `RequireAuthentication`, credenziali di Swagger UI obbligatorie. `MapDocumentationTool` usa le credenziali ricevute come argomento, se complete, anche quando quelle registrate con `Configure<SwaggerSettings>` o `PostConfigure` sono diverse; solo se mancano usa quelle registrate.

## Da TinyAppEngine 4.x a 5.0

`CollectionExtensions.ToListAsync` è rimosso: aveva la stessa firma di `System.Linq.AsyncEnumerable.ToListAsync` di .NET 10 e la chiamata non compilava (`CS0121`). Si usa il metodo di .NET (`using System.Linq;`), che restituisce `List<T>` invece di `IEnumerable<T>`. Le chiamate statiche `CollectionExtensions.ToListAsync(source)` diventano `source.ToListAsync()`; chi conserva il risultato senza `await` in una variabile `ValueTask<IEnumerable<T>>` deve cambiarne il tipo in `ValueTask<List<T>>`.

`DateTimeOffset.ToDateOnly()` senza fuso restituisce la data scritta nel valore, come fa già `ToTimeOnly()`; prima la convertiva in UTC. Per `2026-01-01T00:30+01:00` il risultato passa da `2025-12-31` a `2026-01-01`. Chi vuole la data in UTC usa `value.ToDateOnly(TimeZoneInfo.Utc)`. Il codice continua a compilare: va controllato.

## Da TinyAppEngine.Serialization 2.x a 3.0

`UtcDateTimeConverter` legge come UTC una data senza offset, per esempio `2026-01-15T10:00:00`. Prima la interpretava come ora locale del server. Le date con `Z` o con offset non cambiano. Un client che invia la propria ora locale senza offset deve aggiungerlo, per esempio `2026-01-15T10:00:00+01:00`. La modifica non produce errori di compilazione; il metapacchetto `TinyAppEngine` 5.0 la include.

`AddHttpJsonOptions()` omette solo i valori `null`. Prima ometteva anche `0`, `false`, il primo valore di un enum e gli altri valori predefiniti, che ora compaiono nelle risposte e nel documento JSON. Chi controlla la presenza di un campo per capire se vale zero o `false` deve leggerne il valore.

## Da TinyAppEngine 5.x a 6.0

La libreria di Marco Minerva (`OperationResultTools`) è sostituita da tipi propri, nel namespace `AppEngine.Results`. Si tolgono il riferimento al pacchetto e gli `using OperationResults;`.

| Pacchetto | Nuova versione | Cambia |
|---|---|---|
| `TinyAppEngine.Results.Abstractions` | 1.0 (nuovo) | `Result`, `Result<T>`, `FailureReason`, `ValidationError`, `PaginatedList<T>` |
| `TinyAppEngine.Results` | 2.0 | converte i nuovi tipi; le opzioni diventano `ApiResultOptions`; si aggiunge `ToActionResult` |
| `TinyAppEngine.EFCore` e `.Repositories` | 5.0 e 3.0 | le pagine hanno `pageNumber` (da 1) |
| `TinyAppEngine.Licensing` | 2.0 | `ILicenseAdminService` restituisce i nuovi `Result` |
| `TinyAppEngine.Permissions` | 2.0 | nuovi `Result`; le pagine hanno `pageNumber` (da 1) |

Nel codice:

| Prima | Dopo |
|---|---|
| `FailureReasons.ClientError` con errori per campo | `Result.Invalid(errors)` (`FailureReason.Validation`, 422) |
| `FailureReasons.ClientError` senza errori | `FailureReason.BadRequest` |
| `FailureReasons.InvalidContent` | `FailureReason.BusinessRule` |
| `FailureReasons.InvalidRequest` | `FailureReason.NotAcceptable` |
| `FailureReasons.ItemNotFound` | `FailureReason.NotFound` |
| `FailureReasons.GenericError`, `DatabaseError`, `NetworkError` | `FailureReason.Generic` |
| `ErrorMessage`, `Error` | `ErrorKey`, `Exception` |
| `HasError` | `!Success` |
| `pageIndex`, da zero (anche nel JSON) | `pageNumber`, da 1 |

I fallimenti non portano più un contenuto e non ci sono più la conversione a `bool` né i codici di errore numerici personalizzati. Chi legge le pagine da un client (per esempio un frontend) deve passare a `pageNumber`.
