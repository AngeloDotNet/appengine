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

## Appendice: il piano precedente (`PLAN.md`)
Prima della v2 il lavoro era descritto in `PLAN.md`, un piano in sette fasi senza rotture di compatibilità. La decisione di questo ADR lo ha sostituito con la issue #101; il file è stato rimosso e si recupera con `git show 8218389^:PLAN.md`.

### Punti confluiti nella v2

| `PLAN.md` | Dove è finito |
|---|---|
| Fase 0 (baseline e test) | completata prima della v2; i test sono la rete di sicurezza del refactoring |
| Fasi 1 e 2 (pacchetti, qualità del build) | versioni centralizzate, lock file, SDK fissato, avvisi azzerati e trattati come errori |
| Fase 3 (scrittura del codice) | commenti XML, guard e stile (#148, #149) |
| Fase 4 (performance) | chiave JWT costruita una volta (#133), cache dei `ResourceManager` e interventi sulle estensioni (#149), `AnyAsync` in `ExistsAsync` (#140), fuso orario risolto una volta per richiesta |
| Fase 6, punti 1, 2 e 5 | versionamento (#129), `ToTimeOnly`, middleware di Swagger (#130) |
| Fase 6, punti 3, 4, 7, 9, 11 e 17 | repository, unit of work, paginazione e interceptor (#138-#142) |
| Fase 6, punti 6, 15 e 16 | pacchetti `Errors` e `Results`; la copia interna di `OperationResults` è stata rimossa |
| Fase 6, punti 10, 13 e 14 | API OpenAPI obsolete e `TimeProvider` (#132), `AV0029` soppresso con motivazione (#148) |
| Fase 6, punto 18 | estensioni (#149) e sanificazione dello `User-Agent` (#137) |
| Fase 5 (classi `sealed`, duplicazioni) | la duplicazione di `StringExtensions` è risolta (#226); le classi `sealed` passano alla Fase N (#161) |

### Punti caduti
- **Nessuna rottura di compatibilità** e il confronto delle API pubbliche: la v2 ammette rotture, documentate nel `CHANGELOG.md` e nella [guida di migrazione](../migrazione-v2.md).
- **Aggiornamenti solo patch e minor:** le versioni major restano escluse, ma la scelta si fa caso per caso.
- **README in inglese** (Fase 7): la documentazione è in italiano.
- **Ottimizzazioni non fatte:** `TryGetNonEnumeratedCount` in `IsEmpty` e `GetCount`, ricerca dell'argomento da validare risolta alla costruzione dell'endpoint. Si riprendono solo se una misura le giustifica.
- **Metodi che ripetono LINQ** (Fase 6, punto 8): non affrontato, è la issue #231.
