# 0001. Evolvere AppEngine in un engine con un refactoring

- **Data:** 2026-10-30 (decisione), registrata il 2026-12-24.
- **Stato:** accettata.

## Contesto
L'obiettivo è un engine riutilizzabile per applicazioni gestionali e web, con backend .NET (ASP.NET Core ed EF Core). Il punto di partenza è AppEngine: quattro pacchetti già pubblicati e coperti da test.

Il difetto strutturale principale è `AppEngine.Tools`, che raccoglie aree senza legame tra loro (OpenAPI, autenticazione, serializzazione, risultati, eccezioni, fuso orario, versionamento).

## Decisione

### Refactoring, non riscrittura
Si riparte da AppEngine con rotture volute (versione 2), non da un progetto vuoto. I test esistenti sono la rete di sicurezza, il codice e le decisioni ancora valide restano e i passi sono piccoli e verificabili.

### Pacchetti piccoli e indipendenti
Pacchetti separati per responsabilità, non un monolite; la compatibilità si gestisce con il versionamento semantico.

### Cosa astrarre e cosa no

| Area | Approccio |
|---|---|
| Logging, serializzazione, OpenAPI, versionamento, eccezioni, validazione, email | Non si astrae: si usano `ILogger`, `System.Text.Json`, `Asp.Versioning`, `IExceptionHandler` con `ProblemDetails` e FluentValidation, configurati con default sensati. Niente interfacce sopra interfacce. |
| EF Core | Con cautela: il valore sta in CRUD generico, audit, soft delete e multi-tenancy tramite interceptor e query filter. `IQueryable` resta accessibile. Repository e Unit of Work sono opzionali. |
| Autenticazione | Con cautela: si astraggono identità e permessi (claim, policy, utente corrente), non il provider, così passare da Identity a Keycloak è configurazione. |

### Estrarre, non progettare in astratto
Le funzionalità nascono da un bisogno di applicazioni reali: i moduli nuovi (per esempio email o multi-tenancy) si aggiungono quando un'applicazione li richiede.

## Conseguenze
- Cambiano namespace e pacchetti: le rotture sono volute e vanno descritte nel `CHANGELOG.md`; i pacchetti 1.x pubblicati restano disponibili.
- Rischi da tenere sotto controllo: eccesso di ingegneria, costo di manutenzione (sicurezza e aggiornamenti di .NET) e compatibilità man mano che più applicazioni dipendono dall'engine.
- Il frontend è fuori perimetro, legato all'engine solo dal contratto OpenAPI.
- Il piano di lavoro sta nella issue padre #101.
