![AppEngine: librerie .NET per Web API ASP.NET Core](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner.png)

# AppEngine

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Insieme di librerie per costruire Web API con ASP.NET Core: estensioni di uso comune, registrazione automatica degli endpoint minimal API, accesso ai dati con Entity Framework Core, infrastruttura per OpenAPI e autenticazione, serializzazione JSON, localizzazione, gestione delle eccezioni, validazione delle richieste, header di sicurezza e rate limiting, permessi, multi-tenancy, cache.

## Pacchetti

`TinyAppEngine` è il metapacchetto della v2: oltre alle proprie estensioni porta con sé `Auth`, `EFCore`, `Errors`, `Localization`, `OpenApi`, `Results`, `Security`, `Serialization`, `Tools` e `Validations`. Restano fuori, da aggiungere quando servono, `Auth.Identity`, `Auth.Keycloak`, `Permissions`, `EFCore.Repositories`, `EFCore.UnitOfWork`, `Logging.Serilog`, `Caching` e `Caching.Redis`. Ogni altro pacchetto si può installare anche da solo.

| Pacchetto | Contenuto | Documentazione |
|---|---|---|
| `TinyAppEngine` | Metapacchetto: estensioni, registrazione degli endpoint e i pacchetti della v2 | questa pagina |
| `TinyAppEngine.Logging.Serilog` | Arricchimento dei log Serilog con i dati HTTP (opzionale) | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Logging.Serilog/README.md) |
| `TinyAppEngine.Caching` (opzionale) | Cache in memoria con FusionCache | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Caching/README.md) |
| `TinyAppEngine.Caching.Redis` (opzionale) | Redis come livello distribuito e backplane della cache | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Caching.Redis/README.md) |
| `TinyAppEngine.EFCore` | Entità base, auditing, soft delete, filtri, CRUD generico | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.EFCore/README.md) |
| `TinyAppEngine.EFCore.UnitOfWork` (opzionale) | Unit of work con transazioni esplicite | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.EFCore.UnitOfWork/README.md) |
| `TinyAppEngine.EFCore.Repositories` (opzionale) | Repository che non salva mai, paginazione ordinata con allow-list | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.EFCore.Repositories/README.md) |
| `TinyAppEngine.OpenApi` | Documento OpenAPI per ogni versione, Scalar, Swagger UI, versioning | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.OpenApi/README.md) |
| `TinyAppEngine.Tools` | Schemi di sicurezza OpenAPI: autenticazione semplice e Keycloak | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Tools/README.md) |
| `TinyAppEngine.Auth` | Autenticazione JWT Bearer da configurazione | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Auth/README.md) |
| `TinyAppEngine.Auth.Identity` | Login con ASP.NET Core Identity e JWT | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Auth.Identity/README.md) |
| `TinyAppEngine.Auth.Keycloak` | Access token di un realm Keycloak | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Auth.Keycloak/README.md) |
| `TinyAppEngine.Permissions` | Permessi su database per ruoli e utenti (opzionale) | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Permissions/README.md) |
| `TinyAppEngine.Serialization` | Convertitori JSON e opzioni HTTP | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Serialization/README.md) |
| `TinyAppEngine.Localization` | Localizzazione e fuso orario del client | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Localization/README.md) |
| `TinyAppEngine.Errors` | Gestione delle eccezioni e ProblemDetails | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Errors/README.md) |
| `TinyAppEngine.Security` | Header di sicurezza e rate limiting | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Security/README.md) |
| `TinyAppEngine.Results` | Risultati delle operazioni e ProblemDetails con chiavi di traduzione | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Results/README.md) |
| `TinyAppEngine.Validations` | Validazione delle richieste con FluentValidation | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Validations/README.md) |

Chi arriva dalla v1 trova pacchetti, namespace e cambi di comportamento nella [guida di migrazione](https://github.com/AngeloDotNet/appengine/blob/main/docs/migrazione-v2.md).

## Installazione

Serve il **.NET 10 SDK**.

I pacchetti sono pubblicati su un feed NuGet privato (BaGet), da aggiungere al file `nuget.config` della soluzione:

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
    <add key="Baget" value="http://nuget.aepserver.it/v3/index.json" allowInsecureConnections="true" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="nuget.org">
      <package pattern="*" />
    </packageSource>
    <packageSource key="Baget">
      <package pattern="TinyAppEngine*" />
    </packageSource>
  </packageSourceMapping>
</configuration>
```

> [!WARNING]
> Il feed usa HTTP, quindi la connessione non è cifrata: va usato solo da reti fidate. Il `packageSourceMapping` qui sopra limita il feed ai soli pacchetti `TinyAppEngine*`.

```shell
dotnet add package TinyAppEngine
```

## TinyAppEngine

### Endpoint minimal API

Ogni gruppo di endpoint implementa `IEndpointRouteHandlerBuilder`; la registrazione avviene con una sola chiamata.

```csharp
using AppEngine.Interfaces;
using AppEngine.Routing;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapEndpoints(); // tutte le classi dell'assembly chiamante
app.Run();

public sealed class PingEndpoints : IEndpointRouteHandlerBuilder
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints)
        => endpoints.MapGet("/ping", () => TypedResults.Ok("pong"))
            .ProducesDefaultProblem(StatusCodes.Status500InternalServerError);
}
```

### Estensioni

```csharp
using AppEngine.Enums;
using AppEngine.Extensions;

var id = Guid.Empty.GetValueOrCreateNew(GuidVersion.Version7);
var inRange = 5.IsBetween(1, 10);                          // true
var names = new[] { "Anna", "Luca" };
var filtered = names.WhereIf(true, n => n.StartsWith('A')); // Anna
var hasItems = names.HasItems();                            // true
```

| Ambito | Estensioni principali |
|---|---|
| Stringhe | `HasValue`, `GetValueOrDefault`, `EqualsIgnoreCase`, `ContainsIgnoreCase`, `StartsWithIgnoreCase`, `EndsWithIgnoreCase`, `ReplaceIgnoreCase`, `FirstCharToUpper` |
| Date e orari | `ToDateOnly`, `ToTimeOnly`, `ToDateTimeOffset`, con fuso orario facoltativo |
| Enum | `GetDescription`, `GetDescriptions`, `GetFlags` |
| GUID | `IsEmpty`, `HasValue`, `GetValueOrDefault`, `GetValueOrCreateNew` (versione 4 o 7) |
| Collezioni | `WhereIf`, `ForEach`, `ForEachAsync`, `SelectAsync`, `ToListAsync`, `EmptyIfNull`, `IsNullOrEmpty`, `HasItems`, `GetCount`, `Remove` |
| Confronti | `IsBetween`, con estremi inclusi o esclusi (`BoundaryType`) |

`FirstCharToUpper` non dipende dalla cultura corrente.

### Altro sugli endpoint

- `MapEndpoints` accetta un assembly e un filtro sui tipi; `MapEndpointsFromAssemblyContaining<T>()` usa l'assembly di `T`, `MapEndpoints<T>()` registra una sola classe.
- Per il documento OpenAPI: `ProducesDefaultProblem(...)` dichiara gli stati di errore, `WithResponseDescription(stato, testo)` descrive una risposta, `WithLocationHeader()` dichiara l'intestazione `Location`.

### Log con Serilog (pacchetto `TinyAppEngine.Logging.Serilog`)

`HttpContextEnricher` (namespace `AppEngine.Logging.Serilog`, pacchetto opzionale `TinyAppEngine.Logging.Serilog`) aggiunge agli eventi le proprietà `LevelNumber`, `IsHttp`, `UserName` e `User-Agent`. Richiede `AddHttpContextAccessor()`.

```csharp
using AppEngine.Logging.Serilog;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();
builder.Host.UseSerilog((context, services, configuration) => configuration
    .Enrich.With(new HttpContextEnricher(services.GetRequiredService<IHttpContextAccessor>()))
    .WriteTo.Console());
```

> [!NOTE]
> `UserName` è un dato personale: valutare se conservarlo nei log.

## Struttura del repository

```
src/
├── AppEngine/                 # TinyAppEngine
├── AppEngine.Auth/            # TinyAppEngine.Auth
├── AppEngine.Auth.Identity/   # TinyAppEngine.Auth.Identity
├── AppEngine.Auth.Keycloak/   # TinyAppEngine.Auth.Keycloak
├── AppEngine.Permissions/     # TinyAppEngine.Permissions
├── AppEngine.Caching/         # TinyAppEngine.Caching (opzionale)
├── AppEngine.Caching.Redis/   # TinyAppEngine.Caching.Redis (opzionale)
├── AppEngine.EFCore/          # TinyAppEngine.EFCore
├── AppEngine.EFCore.Repositories/  # TinyAppEngine.EFCore.Repositories (opzionale)
├── AppEngine.EFCore.UnitOfWork/    # TinyAppEngine.EFCore.UnitOfWork (opzionale)
├── AppEngine.Errors/          # TinyAppEngine.Errors
├── AppEngine.Security/        # TinyAppEngine.Security
├── AppEngine.Localization/    # TinyAppEngine.Localization
├── AppEngine.Logging.Serilog/ # TinyAppEngine.Logging.Serilog (opzionale)
├── AppEngine.OpenApi/         # TinyAppEngine.OpenApi
├── AppEngine.Results/         # TinyAppEngine.Results
├── AppEngine.Serialization/   # TinyAppEngine.Serialization
├── AppEngine.Tools/           # TinyAppEngine.Tools
└── AppEngine.Validations/     # TinyAppEngine.Validations
tests/                      # un progetto di test per ogni libreria, più test di integrazione e di architettura
AppEngine.slnx
Directory.Packages.props    # versioni dei pacchetti NuGet
global.json                 # versione dell'SDK
```

## Sviluppo

`global.json` richiede un SDK .NET 10 (10.0.400 o successivo). Le versioni dei pacchetti stanno solo in `Directory.Packages.props`; dopo averne cambiata una, `dotnet restore` aggiorna i file `packages.lock.json`, che vanno committati insieme alla modifica.

Gli avvisi di compilazione sono errori (`Directory.Build.props`), tranne le vulnerabilità basse e moderate segnalate da NuGet (`NU1901`, `NU1902`).

```shell
dotnet build AppEngine.slnx -c Release
dotnet test AppEngine.slnx
```

Il branch di integrazione è `develop`; `main` contiene il codice rilasciato. La versione dei pacchetti è calcolata da Nerdbank.GitVersioning. Le modifiche sono registrate nel [CHANGELOG](https://github.com/AngeloDotNet/appengine/blob/main/CHANGELOG.md). Per proporre modifiche vedi [CONTRIBUTING](https://github.com/AngeloDotNet/appengine/blob/main/CONTRIBUTING.md).

## Compatibilità

- **.NET:** SDK 10.0.400 o successivo, come in `global.json`; nessuna versione preview. I pacchetti puntano a `net10.0` e ASP.NET Core 10.
- **Dipendenze:** versioni fissate in `Directory.Packages.props`. `OperationResultTools` resta alla 1.x: la 2.x è solo per `net11.0`.
- **Pacchetti AppEngine:** `TinyAppEngine` porta con sé i dieci pacchetti non opzionali. `TinyAppEngine.EFCore` porta `TinyAppEngine.Validations`; `TinyAppEngine.Tools` porta `TinyAppEngine.Auth` e `TinyAppEngine.OpenApi`.
- **Nomi:** con `TinyAppEngine` installato, nel codice scritto in un namespace `AppEngine.*` il nome `Results` indica il namespace `AppEngine.Results`; per `Results` di ASP.NET Core si usa il nome completo `Microsoft.AspNetCore.Http.Results` (o `TypedResults`).

## Sicurezza

- Le vulnerabilità si segnalano in modo riservato, mai con una issue pubblica: vedi [SECURITY](https://github.com/AngeloDotNet/appengine/blob/main/SECURITY.md).
- Il feed NuGet indicato sopra è HTTP: usarlo solo da reti fidate, come detto nell'avviso.
- Nessun segreto nel repository: chiavi JWT, password di Swagger UI e stringhe di connessione arrivano da variabili d'ambiente o da User Secrets (dettagli nei README di [Auth](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Auth/README.md) e [OpenApi](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.OpenApi/README.md)).
- OpenAPI, Scalar e Swagger UI vanno esposti solo in Development.
- Nel progetto che li usa, controllare le vulnerabilità dei pacchetti con `dotnet list package --vulnerable --include-transitive`.

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
