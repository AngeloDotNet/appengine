![AppEngine: librerie .NET per Web API ASP.NET Core](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner.png)

# AppEngine

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Librerie per costruire Web API con ASP.NET Core: un metapacchetto con le funzioni di uso comune e pacchetti da aggiungere quando servono.

[Pacchetti](#pacchetti) · [Installazione](#installazione) · [Documentazione](#documentazione) · [Sicurezza](#sicurezza) · [Licenza](#licenza)

## Pacchetti

[`TinyAppEngine`](https://github.com/AngeloDotNet/appengine/blob/main/docs/metapacchetto.md) è il metapacchetto. Il nome completo di ogni pacchetto è `TinyAppEngine.` seguito da quello in tabella, e ogni nome porta al suo README.

| Area | Nel metapacchetto | Da aggiungere quando serve |
|---|---|---|
| Web API | [OpenApi](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.OpenApi/README.md) · [Validations](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Validations/README.md) · [Errors](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Errors/README.md) · [Results](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Results/README.md) · [Results.Abstractions](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Results.Abstractions/README.md) · [Serialization](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Serialization/README.md) · [Localization](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Localization/README.md) | — |
| Sicurezza e accesso | [Auth](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Auth/README.md) · [Security](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Security/README.md) · [Tools](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Tools/README.md) | [Auth.Identity](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Auth.Identity/README.md) · [Auth.Keycloak](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Auth.Keycloak/README.md) · [Licensing](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Licensing/README.md) · [Permissions](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Permissions/README.md) |
| Accesso ai dati | [EFCore](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.EFCore/README.md) | [EFCore.Repositories](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.EFCore.Repositories/README.md) · [EFCore.UnitOfWork](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.EFCore.UnitOfWork/README.md) |
| Cache, log e diagnostica | — | [Caching](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Caching/README.md) · [Caching.Redis](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Caching.Redis/README.md) · [Logging.Serilog](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Logging.Serilog/README.md) · [HealthChecks](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.HealthChecks/README.md) · [CorrelationId](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.CorrelationId/README.md) · [Idempotency](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Idempotency/README.md) · [Idempotency.Redis](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Idempotency.Redis/README.md) |

Cosa contiene ogni pacchetto: [elenco dei pacchetti](https://github.com/AngeloDotNet/appengine/blob/main/docs/pacchetti.md).

## Installazione

Serve il **.NET 10 SDK**. I pacchetti sono su un feed NuGet privato (BaGet): prima [aggiungilo al file `nuget.config`](https://github.com/AngeloDotNet/appengine/blob/main/docs/installazione.md), poi installa ciò che serve.

```shell
dotnet add package TinyAppEngine
```

> [!WARNING]
> Il feed usa HTTP, quindi la connessione non è cifrata: va usato solo da reti fidate.

> [!IMPORTANT]
> **Le versioni 1.x sono sconsigliate.** Le versioni 1.x di `TinyAppEngine`, `TinyAppEngine.EFCore`, `TinyAppEngine.Tools` e `TinyAppEngine.Validations` non sono più sviluppate. Nei progetti nuovi usa le versioni correnti; in quelli esistenti pianifica l'aggiornamento con la [guida di migrazione](https://github.com/AngeloDotNet/appengine/blob/main/docs/migrazione-v2.md).

## Documentazione

- [Elenco dei pacchetti](https://github.com/AngeloDotNet/appengine/blob/main/docs/pacchetti.md), [metapacchetto](https://github.com/AngeloDotNet/appengine/blob/main/docs/metapacchetto.md) e [concorrenza](https://github.com/AngeloDotNet/appengine/blob/main/docs/concorrenza.md)
- [Wiki di AppEngine](http://wiki.aepserver.it/appengine/intro): le pagine dei pacchetti raccolte per area
- [Guida di migrazione](https://github.com/AngeloDotNet/appengine/blob/main/docs/migrazione-v2.md) e [decisioni di architettura](https://github.com/AngeloDotNet/appengine/blob/main/docs/adr/0001-refactoring-di-appengine-in-engine.md)
- [Sviluppo](https://github.com/AngeloDotNet/appengine/blob/main/docs/sviluppo.md): struttura del repository, build, test e compatibilità
- [Dipendenze](https://github.com/AngeloDotNet/appengine/blob/main/docs/dipendenze.md): solo pacchetti NuGet con licenza MIT o Apache-2.0
- [CHANGELOG](https://github.com/AngeloDotNet/appengine/blob/main/CHANGELOG.md) e [CONTRIBUTING](https://github.com/AngeloDotNet/appengine/blob/main/CONTRIBUTING.md)

## Sicurezza

- Le vulnerabilità si segnalano in modo riservato, mai con una issue pubblica: vedi [SECURITY](https://github.com/AngeloDotNet/appengine/blob/main/SECURITY.md).
- Nessun segreto nel repository: chiavi JWT, password di Swagger UI e stringhe di connessione arrivano da variabili d'ambiente o da User Secrets (dettagli nei README di [Auth](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Auth/README.md) e [OpenApi](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.OpenApi/README.md)).
- OpenAPI, Scalar e Swagger UI vanno esposti solo in Development.
- Nel progetto che li usa, controllare le vulnerabilità dei pacchetti con `dotnet list package --vulnerable --include-transitive`.

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
