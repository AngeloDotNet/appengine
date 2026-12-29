![AppEngine: librerie .NET per Web API ASP.NET Core](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner.png)

# AppEngine

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Insieme di librerie per costruire Web API con ASP.NET Core: estensioni di uso comune, registrazione automatica degli endpoint minimal API, accesso ai dati con Entity Framework Core, infrastruttura per OpenAPI e autenticazione, serializzazione JSON, localizzazione, gestione delle eccezioni, validazione delle richieste, header di sicurezza e rate limiting, permessi, multi-tenancy, cache.

[Pacchetti](#pacchetti) · [Installazione](#installazione) · [Il metapacchetto TinyAppEngine](#il-metapacchetto-tinyappengine) · [Documentazione](#documentazione) · [Struttura del repository](#struttura-del-repository) · [Sviluppo](#sviluppo) · [Compatibilità](#compatibilità) · [Sicurezza](#sicurezza) · [Dipendenze](#dipendenze) · [Licenza](#licenza)

## Pacchetti

`TinyAppEngine` è il metapacchetto: oltre alle proprie estensioni porta con sé i dieci pacchetti segnati «sì». Gli altri si aggiungono quando servono; ogni pacchetto si può installare anche da solo.

### Web API

| Pacchetto | Contenuto | Nel metapacchetto | Documentazione |
|---|---|---|---|
| `TinyAppEngine` | Metapacchetto, estensioni e registrazione degli endpoint | è lui | [questa pagina](#il-metapacchetto-tinyappengine) |
| `TinyAppEngine.OpenApi` | Documento OpenAPI per ogni versione, Scalar, Swagger UI, versioning | sì | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.OpenApi/README.md) |
| `TinyAppEngine.Validations` | Validazione delle richieste con FluentValidation | sì | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Validations/README.md) |
| `TinyAppEngine.Errors` | Gestione delle eccezioni e ProblemDetails | sì | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Errors/README.md) |
| `TinyAppEngine.Results` | Risultati delle operazioni e ProblemDetails con chiavi di traduzione | sì | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Results/README.md) |
| `TinyAppEngine.Serialization` | Convertitori JSON e opzioni HTTP | sì | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Serialization/README.md) |
| `TinyAppEngine.Localization` | Localizzazione e fuso orario del client | sì | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Localization/README.md) |

### Sicurezza e accesso

| Pacchetto | Contenuto | Nel metapacchetto | Documentazione |
|---|---|---|---|
| `TinyAppEngine.Auth` | Autenticazione JWT Bearer da configurazione | sì | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Auth/README.md) |
| `TinyAppEngine.Auth.Identity` | Login con ASP.NET Core Identity e JWT | no | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Auth.Identity/README.md) |
| `TinyAppEngine.Auth.Keycloak` | Access token di un realm Keycloak | no | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Auth.Keycloak/README.md) |
| `TinyAppEngine.Permissions` | Permessi su database per ruoli e utenti | no | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Permissions/README.md) |
| `TinyAppEngine.Security` | Header di sicurezza e rate limiting | sì | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Security/README.md) |
| `TinyAppEngine.Tools` | Schemi di sicurezza OpenAPI: autenticazione semplice e Keycloak | sì | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Tools/README.md) |

### Accesso ai dati

| Pacchetto | Contenuto | Nel metapacchetto | Documentazione |
|---|---|---|---|
| `TinyAppEngine.EFCore` | Entità base, auditing, soft delete, filtri, multi-tenancy, CRUD generico | sì | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.EFCore/README.md) |
| `TinyAppEngine.EFCore.Repositories` | Repository che non salva mai, paginazione ordinata con allow-list | no | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.EFCore.Repositories/README.md) |
| `TinyAppEngine.EFCore.UnitOfWork` | Unit of work con transazioni esplicite | no | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.EFCore.UnitOfWork/README.md) |

### Cache e log

| Pacchetto | Contenuto | Nel metapacchetto | Documentazione |
|---|---|---|---|
| `TinyAppEngine.Caching` | Cache in memoria con FusionCache | no | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Caching/README.md) |
| `TinyAppEngine.Caching.Redis` | Redis come livello distribuito e backplane della cache | no | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Caching.Redis/README.md) |
| `TinyAppEngine.Logging.Serilog` | Arricchimento dei log Serilog con i dati HTTP | no | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Logging.Serilog/README.md) |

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

## Il metapacchetto TinyAppEngine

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

## Documentazione

- **Un README per pacchetto**, con le stesse sezioni: funzionalità, installazione, uso, configurazione, sicurezza, note e limiti, compatibilità, licenza (le sezioni che non servono mancano).
- [Wiki di AppEngine](http://wiki.aepserver.it/appengine/intro): le pagine dei pacchetti raccolte per area.
- [Guida di migrazione dalla v1](https://github.com/AngeloDotNet/appengine/blob/main/docs/migrazione-v2.md): pacchetti, namespace e cambi di comportamento.
- [CHANGELOG](https://github.com/AngeloDotNet/appengine/blob/main/CHANGELOG.md), [CONTRIBUTING](https://github.com/AngeloDotNet/appengine/blob/main/CONTRIBUTING.md), [SECURITY](https://github.com/AngeloDotNet/appengine/blob/main/SECURITY.md) e le [decisioni di architettura](https://github.com/AngeloDotNet/appengine/blob/main/docs/adr/0001-refactoring-di-appengine-in-engine.md).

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

## Dipendenze

Sono elencati tutti i pacchetti NuGet che il repository dichiara. Le versioni stanno solo in [Directory.Packages.props](https://github.com/AngeloDotNet/appengine/blob/main/Directory.Packages.props). Le dipendenze transitive si vedono con `dotnet list package --include-transitive`.

### Arrivano a chi installa i pacchetti

I nomi in «Usato da» sono senza il prefisso `TinyAppEngine.`; oltre a questi i pacchetti usano il framework condiviso `Microsoft.AspNetCore.App`.

| Pacchetto NuGet | Autore | Licenza | Usato da |
|---|---|---|---|
| [`Asp.Versioning.Http`](https://www.nuget.org/packages/Asp.Versioning.Http) | .NET Foundation and Contributors | MIT | OpenApi |
| [`Asp.Versioning.Mvc.ApiExplorer`](https://www.nuget.org/packages/Asp.Versioning.Mvc.ApiExplorer) | .NET Foundation and Contributors | MIT | OpenApi |
| [`Asp.Versioning.OpenApi`](https://www.nuget.org/packages/Asp.Versioning.OpenApi) | .NET Foundation and Contributors | MIT | OpenApi |
| [`FluentValidation`](https://www.nuget.org/packages/FluentValidation) | Jeremy Skinner | Apache-2.0 | Validations (tramite il pacchetto seguente) |
| [`FluentValidation.DependencyInjectionExtensions`](https://www.nuget.org/packages/FluentValidation.DependencyInjectionExtensions) | Jeremy Skinner | Apache-2.0 | Validations |
| [`Microsoft.AspNetCore.Authentication.JwtBearer`](https://www.nuget.org/packages/Microsoft.AspNetCore.Authentication.JwtBearer) | Microsoft | MIT | Auth, Auth.Keycloak |
| [`Microsoft.AspNetCore.OpenApi`](https://www.nuget.org/packages/Microsoft.AspNetCore.OpenApi) | Microsoft | MIT | `TinyAppEngine`, OpenApi |
| [`Microsoft.Bcl.Cryptography`](https://www.nuget.org/packages/Microsoft.Bcl.Cryptography) | Microsoft | MIT | Auth, Auth.Keycloak |
| [`Microsoft.EntityFrameworkCore`](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore) | Microsoft | MIT | EFCore, EFCore.Repositories, EFCore.UnitOfWork, Permissions |
| [`Microsoft.EntityFrameworkCore.Relational`](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore.Relational) | Microsoft | MIT | EFCore, EFCore.UnitOfWork, Permissions |
| [`Microsoft.Extensions.Caching.StackExchangeRedis`](https://www.nuget.org/packages/Microsoft.Extensions.Caching.StackExchangeRedis) | Microsoft | MIT | Caching.Redis |
| [`OperationResultTools`](https://www.nuget.org/packages/OperationResultTools) | Marco Minerva | MIT | EFCore, EFCore.Repositories, Permissions |
| [`OperationResultTools.AspNetCore.Http`](https://www.nuget.org/packages/OperationResultTools.AspNetCore.Http) | Marco Minerva | MIT | Results |
| [`Scalar.AspNetCore`](https://www.nuget.org/packages/Scalar.AspNetCore) | Scalar | MIT | OpenApi |
| [`Serilog.AspNetCore`](https://www.nuget.org/packages/Serilog.AspNetCore) | Microsoft, Serilog Contributors | Apache-2.0 | Logging.Serilog |
| [`Swashbuckle.AspNetCore.SwaggerUI`](https://www.nuget.org/packages/Swashbuckle.AspNetCore.SwaggerUI) | domaindrivendev | MIT | OpenApi |
| [`ZiggyCreatures.FusionCache`](https://www.nuget.org/packages/ZiggyCreatures.FusionCache) | Jody Donetti | MIT | Caching |
| [`ZiggyCreatures.FusionCache.Backplane.StackExchangeRedis`](https://www.nuget.org/packages/ZiggyCreatures.FusionCache.Backplane.StackExchangeRedis) | Jody Donetti | MIT | Caching.Redis |
| [`ZiggyCreatures.FusionCache.Serialization.SystemTextJson`](https://www.nuget.org/packages/ZiggyCreatures.FusionCache.Serialization.SystemTextJson) | Jody Donetti | MIT | Caching.Redis |

### Solo per build e test

| Pacchetto NuGet | Autore | Licenza | Usato da |
|---|---|---|---|
| [`coverlet.collector`](https://www.nuget.org/packages/coverlet.collector) | tonerdo | MIT | test: copertura del codice |
| [`Microsoft.AspNetCore.TestHost`](https://www.nuget.org/packages/Microsoft.AspNetCore.TestHost) | Microsoft | MIT | test: server in memoria |
| [`Microsoft.EntityFrameworkCore.Sqlite`](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore.Sqlite) | Microsoft | MIT | test: database SQLite in memoria |
| [`Microsoft.NET.Test.Sdk`](https://www.nuget.org/packages/Microsoft.NET.Test.Sdk) | Microsoft | MIT | test: esecuzione |
| [`Nerdbank.GitVersioning`](https://www.nuget.org/packages/Nerdbank.GitVersioning) | Andrew Arnott | MIT | build: numero di versione dei pacchetti |
| [`xunit`](https://www.nuget.org/packages/xunit) | James Newkirk, Brad Wilson | Apache-2.0 | test |
| [`xunit.runner.visualstudio`](https://www.nuget.org/packages/xunit.runner.visualstudio) | James Newkirk, Brad Wilson | Apache-2.0 | test: esecuzione |
| [`ZiggyCreatures.FusionCache.Backplane.Memory`](https://www.nuget.org/packages/ZiggyCreatures.FusionCache.Backplane.Memory) | Jody Donetti | MIT | test: backplane in memoria |

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
