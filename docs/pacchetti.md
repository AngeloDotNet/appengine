# Pacchetti

[← README principale](../README.md)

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
