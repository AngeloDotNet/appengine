![AppEngine: librerie .NET per Web API ASP.NET Core](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner.png)

# AppEngine

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Insieme di librerie per costruire Web API con ASP.NET Core: estensioni di uso comune, registrazione automatica degli endpoint minimal API, accesso ai dati con Entity Framework Core, infrastruttura per OpenAPI e autenticazione, serializzazione JSON, localizzazione, gestione delle eccezioni, validazione delle richieste, header di sicurezza e rate limiting, permessi, licenze, multi-tenancy, cache, health check, correlation ID, idempotenza.

[Pacchetti](#pacchetti) · [Installazione](#installazione) · [Documentazione](#documentazione) · [Struttura](#struttura-del-repository) · [Sicurezza](#sicurezza) · [Dipendenze](#dipendenze) · [Licenza](#licenza)

## Pacchetti

`TinyAppEngine` è il metapacchetto: oltre alle proprie estensioni porta con sé gli undici pacchetti segnati «sì». Gli altri si aggiungono quando servono; ogni pacchetto si può installare anche da solo.

### Web API

| Pacchetto | Contenuto | Nel metapacchetto | Documentazione |
|---|---|---|---|
| `TinyAppEngine` | Metapacchetto, estensioni e registrazione degli endpoint | è lui | [Guida](https://github.com/AngeloDotNet/appengine/blob/main/docs/metapacchetto.md) |
| `TinyAppEngine.OpenApi` | Documento OpenAPI per ogni versione, Scalar, Swagger UI, versioning | sì | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.OpenApi/README.md) |
| `TinyAppEngine.Validations` | Validazione delle richieste con FluentValidation | sì | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Validations/README.md) |
| `TinyAppEngine.Errors` | Gestione delle eccezioni e ProblemDetails | sì | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Errors/README.md) |
| `TinyAppEngine.Results` | Risultati delle operazioni e ProblemDetails con chiavi di traduzione | sì | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Results/README.md) |
| `TinyAppEngine.Results.Abstractions` | `Result` e `PaginatedList` senza dipendenze, anche per il dominio | sì | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Results.Abstractions/README.md) |
| `TinyAppEngine.Serialization` | Convertitori JSON e opzioni HTTP | sì | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Serialization/README.md) |
| `TinyAppEngine.Localization` | Localizzazione e fuso orario del client | sì | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Localization/README.md) |

### Sicurezza e accesso

| Pacchetto | Contenuto | Nel metapacchetto | Documentazione |
|---|---|---|---|
| `TinyAppEngine.Auth` | Autenticazione JWT Bearer da configurazione | sì | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Auth/README.md) |
| `TinyAppEngine.Auth.Identity` | Login con ASP.NET Core Identity e JWT | no | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Auth.Identity/README.md) |
| `TinyAppEngine.Auth.Keycloak` | Access token di un realm Keycloak | no | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Auth.Keycloak/README.md) |
| `TinyAppEngine.Licensing` | Licenze di aziende e utenti: piani, posti e quote | no | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Licensing/README.md) |
| `TinyAppEngine.Permissions` | Permessi su database per ruoli e utenti | no | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Permissions/README.md) |
| `TinyAppEngine.Security` | Header di sicurezza e rate limiting | sì | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Security/README.md) |
| `TinyAppEngine.Tools` | Schemi di sicurezza OpenAPI: autenticazione semplice e Keycloak | sì | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Tools/README.md) |

### Accesso ai dati

| Pacchetto | Contenuto | Nel metapacchetto | Documentazione |
|---|---|---|---|
| `TinyAppEngine.EFCore` | Entità base, auditing, soft delete, filtri, multi-tenancy, CRUD generico | sì | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.EFCore/README.md) |
| `TinyAppEngine.EFCore.Repositories` | Repository che non salva mai, paginazione ordinata con allow-list | no | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.EFCore.Repositories/README.md) |
| `TinyAppEngine.EFCore.UnitOfWork` | Unit of work con transazioni esplicite | no | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.EFCore.UnitOfWork/README.md) |

### Cache, log e diagnostica

| Pacchetto | Contenuto | Nel metapacchetto | Documentazione |
|---|---|---|---|
| `TinyAppEngine.Caching` | Cache in memoria con FusionCache | no | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Caching/README.md) |
| `TinyAppEngine.Caching.Redis` | Redis come livello distribuito e backplane della cache, controllo di salute | no | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Caching.Redis/README.md) |
| `TinyAppEngine.Logging.Serilog` | Arricchimento dei log Serilog con i dati HTTP | no | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Logging.Serilog/README.md) |
| `TinyAppEngine.HealthChecks` | Endpoint di liveness e readiness, controllo del database | no | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.HealthChecks/README.md) |
| `TinyAppEngine.CorrelationId` | Identificativo di richiesta in risposta e nei log | no | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.CorrelationId/README.md) |
| `TinyAppEngine.Idempotency` | Una sola esecuzione per le richieste ripetute con `Idempotency-Key` | no | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Idempotency/README.md) |
| `TinyAppEngine.Idempotency.Redis` | Chiavi di idempotenza su Redis, condivise tra più istanze | no | [README](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Idempotency.Redis/README.md) |

## Installazione

Serve il **.NET 10 SDK**. I pacchetti sono su un feed NuGet privato (BaGet): prima [aggiungilo al file `nuget.config`](https://github.com/AngeloDotNet/appengine/blob/main/docs/installazione.md), poi installa ciò che serve.

```shell
dotnet add package TinyAppEngine
```

> [!WARNING]
> Il feed usa HTTP, quindi la connessione non è cifrata: va usato solo da reti fidate.

## Documentazione

| Documento | Contenuto |
|---|---|
| [Installazione](https://github.com/AngeloDotNet/appengine/blob/main/docs/installazione.md) | Configurazione del feed NuGet |
| [Metapacchetto](https://github.com/AngeloDotNet/appengine/blob/main/docs/metapacchetto.md) | Endpoint minimal API ed estensioni di `TinyAppEngine` |
| [Concorrenza](https://github.com/AngeloDotNet/appengine/blob/main/docs/concorrenza.md) | Concorrenza ottimistica e blocco di riga con `TinyAppEngine.EFCore` |
| README dei pacchetti (nelle tabelle sopra) | Funzionalità, uso, configurazione e sicurezza di ogni pacchetto |
| [Wiki di AppEngine](http://wiki.aepserver.it/appengine/intro) | Le pagine dei pacchetti raccolte per area |
| [Migrazione dalla v1](https://github.com/AngeloDotNet/appengine/blob/main/docs/migrazione-v2.md) | Pacchetti, namespace e cambi di comportamento |
| [Sviluppo](https://github.com/AngeloDotNet/appengine/blob/main/docs/sviluppo.md) | Struttura del repository, build, test e compatibilità |
| [Dipendenze](https://github.com/AngeloDotNet/appengine/blob/main/docs/dipendenze.md) | Pacchetti NuGet dichiarati, con autore e licenza |
| [CHANGELOG](https://github.com/AngeloDotNet/appengine/blob/main/CHANGELOG.md) e [CONTRIBUTING](https://github.com/AngeloDotNet/appengine/blob/main/CONTRIBUTING.md) | Modifiche e come proporne |
| [SECURITY](https://github.com/AngeloDotNet/appengine/blob/main/SECURITY.md) | Segnalazione delle vulnerabilità |
| [Decisioni di architettura](https://github.com/AngeloDotNet/appengine/blob/main/docs/adr/0001-refactoring-di-appengine-in-engine.md) | Le motivazioni della v2 |

## Struttura del repository

```
src/     # una cartella per pacchetto
tests/   # test di ogni libreria, di integrazione e di architettura
docs/    # guide, immagini e decisioni di architettura
```

## Sicurezza

- Le vulnerabilità si segnalano in modo riservato, mai con una issue pubblica: vedi [SECURITY](https://github.com/AngeloDotNet/appengine/blob/main/SECURITY.md).
- Il feed NuGet è HTTP: usarlo solo da reti fidate, come detto nell'avviso.
- Nessun segreto nel repository: chiavi JWT, password di Swagger UI e stringhe di connessione arrivano da variabili d'ambiente o da User Secrets (dettagli nei README di [Auth](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Auth/README.md) e [OpenApi](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.OpenApi/README.md)).
- OpenAPI, Scalar e Swagger UI vanno esposti solo in Development.
- Nel progetto che li usa, controllare le vulnerabilità dei pacchetti con `dotnet list package --vulnerable --include-transitive`.

## Dipendenze

Il repository usa solo pacchetti NuGet con licenza MIT o Apache-2.0. L'elenco completo, con autore, licenza e pacchetti che li usano, è in [Dipendenze](https://github.com/AngeloDotNet/appengine/blob/main/docs/dipendenze.md).

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
