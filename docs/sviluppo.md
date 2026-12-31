# Sviluppo

[← README principale](../README.md)

## Struttura del repository

In `AppEngine.slnx` i progetti di `src/` sono divisi in due cartelle di soluzione: `metapackage` (il metapacchetto e ciò che porta con sé) e `optional`. Su disco stanno tutti in `src/`. Un pacchetto nuovo va nella cartella giusta.

```
src/
├── AppEngine/                 # TinyAppEngine
├── AppEngine.Auth/            # TinyAppEngine.Auth
├── AppEngine.Auth.Identity/   # TinyAppEngine.Auth.Identity (opzionale)
├── AppEngine.Auth.Keycloak/   # TinyAppEngine.Auth.Keycloak (opzionale)
├── AppEngine.Permissions/     # TinyAppEngine.Permissions (opzionale)
├── AppEngine.Licensing/       # TinyAppEngine.Licensing (opzionale)
├── AppEngine.Caching/         # TinyAppEngine.Caching (opzionale)
├── AppEngine.Caching.Redis/   # TinyAppEngine.Caching.Redis (opzionale)
├── AppEngine.EFCore/          # TinyAppEngine.EFCore
├── AppEngine.EFCore.Repositories/  # TinyAppEngine.EFCore.Repositories (opzionale)
├── AppEngine.EFCore.UnitOfWork/    # TinyAppEngine.EFCore.UnitOfWork (opzionale)
├── AppEngine.Errors/          # TinyAppEngine.Errors
├── AppEngine.CorrelationId/   # TinyAppEngine.CorrelationId (opzionale)
├── AppEngine.HealthChecks/    # TinyAppEngine.HealthChecks (opzionale)
├── AppEngine.Idempotency/     # TinyAppEngine.Idempotency (opzionale)
├── AppEngine.Idempotency.Redis/ # TinyAppEngine.Idempotency.Redis (opzionale)
├── AppEngine.Security/        # TinyAppEngine.Security
├── AppEngine.Localization/    # TinyAppEngine.Localization
├── AppEngine.Logging.Serilog/ # TinyAppEngine.Logging.Serilog (opzionale)
├── AppEngine.OpenApi/         # TinyAppEngine.OpenApi
├── AppEngine.Results/         # TinyAppEngine.Results
├── AppEngine.Results.Abstractions/ # TinyAppEngine.Results.Abstractions
├── AppEngine.Serialization/   # TinyAppEngine.Serialization
├── AppEngine.Tools/           # TinyAppEngine.Tools
└── AppEngine.Validations/     # TinyAppEngine.Validations
tests/                      # un progetto di test per ogni libreria, più test di integrazione e di architettura
AppEngine.slnx
Directory.Packages.props    # versioni dei pacchetti NuGet
global.json                 # versione dell'SDK
```

## Build e test

`global.json` richiede un SDK .NET 10 (10.0.400 o successivo). Le versioni dei pacchetti stanno solo in `Directory.Packages.props`; dopo averne cambiata una, `dotnet restore` aggiorna i file `packages.lock.json`, che vanno committati insieme alla modifica.

Gli avvisi di compilazione sono errori (`Directory.Build.props`), tranne le vulnerabilità basse e moderate segnalate da NuGet (`NU1901`, `NU1902`).

```shell
dotnet build AppEngine.slnx -c Release
dotnet test AppEngine.slnx
```

Alcuni test usano un server vero e risultano saltati se la variabile manca: `TestRedis__Host` e `TestRedis__Password` per Redis, `TestSqlServer__ConnectionString` e `TestPostgreSql__ConnectionString` (senza nome del database: ogni test ne crea uno e lo rimuove) per il blocco di riga.

Senza un server Redis, per i test si può usare [Garnet](https://github.com/microsoft/garnet) (MIT), installato come strumento `dotnet` e avviato con `--lua --lua-transaction-mode`, così gli script restano atomici come in Redis.

Il branch di integrazione è `develop`; `main` contiene il codice rilasciato. La versione dei pacchetti è calcolata da Nerdbank.GitVersioning. Le modifiche sono registrate nel [CHANGELOG](../CHANGELOG.md). Per proporre modifiche vedi [CONTRIBUTING](../CONTRIBUTING.md).

## Compatibilità

- **.NET:** SDK 10.0.400 o successivo, come in `global.json`; nessuna versione preview. I pacchetti puntano a `net10.0` e ASP.NET Core 10.
- **Dipendenze:** versioni fissate in `Directory.Packages.props`.
- **Pacchetti AppEngine:** `TinyAppEngine` porta con sé gli undici pacchetti non opzionali. `TinyAppEngine.EFCore` porta `TinyAppEngine.Validations`; `TinyAppEngine.Tools` porta `TinyAppEngine.Auth` e `TinyAppEngine.OpenApi`.
- **Nomi:** con `TinyAppEngine.Results.Abstractions` installato, anche solo come dipendenza di un altro pacchetto AppEngine, nel codice scritto in un namespace `AppEngine.*` il nome `Results` indica il namespace `AppEngine.Results`; per `Results` di ASP.NET Core si usa il nome completo `Microsoft.AspNetCore.Http.Results` (o `TypedResults`).
