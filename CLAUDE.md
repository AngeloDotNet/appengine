# Regole di sviluppo

## Regole
I moduli sono in `.claude/rules/` e Claude Code li carica da solo. Sempre caricati: `core.md` (con le regole minime di Git, §5c), `lavoro.md` e `security.md`; nei profili standard e strutturato anche `workflow.md`, `qualita.md`, `git-flusso.md` e `documentazione.md`; `operativita.md` solo sui file `.github/**` (il profilo `mini` li sposta in `.claude/rules-optional/`; lo `standard` usa per quattro moduli le versioni brevi di `_template/rules-standard/`, con il testo completo in `.claude/rules-optional/dettaglio/`); `security-strutturato.md` solo nel profilo `strutturato`. Caricati solo sui file corrispondenti (`paths:` nell'intestazione): `contratto.md` (backend e frontend), `frontend.md`, `frontend-angular.md` e `frontend-sicurezza-test.md` (`**/*.{ts,html,css,scss}`, `angular.json`, `tsconfig*.json`), `blazor.md` (`**/*.{razor,razor.cs,razor.css}`; solo frontend Blazor), `backend.md`, `backend-regole.md`, `backend-architecture.md` e `backend-app.md` (`**/*.{cs,csproj,props}`), `operativita.md` (`**/.github/**`), `osservabilita.md` (`**/*.{cs,csproj,props}`, Dockerfile, compose, `observability/`), `security-backend.md` (come i moduli backend), `security-avanzata.md` (come i moduli backend, più `package.json`, i lock file, `.github/**`, Dockerfile, compose e `docs/dati-personali.md`) e le regole di sicurezza frontend sono nella §9 di `frontend.md`. I moduli opzionali stanno in `.claude/rules-optional/` (non si caricano) e si attivano spostandoli in `.claude/rules/` e annotandolo qui: `feature-workflow.md`, `backend-email.md`, `backend-infra.md`, `mobile.md` (solo se il progetto ha un client mobile), `docker.md` (solo su richiesta esplicita). Fa eccezione `git-pr-rilascio.md` (pull request, rilascio, skill), che resta sempre in `.claude/rules-optional/` e si legge con `Read` prima di una PR, un tag o un rilascio. Per verificare cosa è caricato: `/context`. Non aggiungere altri `.md` in `.claude/rules/` se non sono regole: vengono caricati tutti.

Con la sincronizzazione attiva per il progetto (`"sincronizzazione": true` nella sua voce di `~/.claude/kit-progetti.json`, spenta per default) le regole si allineano da sole all'avvio della sessione; le domande in sospeso si risolvono una alla volta con `/kit:regole` (caso C).

- **Versione delle regole copiate:** `core.md` v4.11 del 2026-12-29
- **Moduli rimossi o non attivati (fuori ambito):** frontend, frontend-angular, frontend-sicurezza-test, blazor, mobile (libreria .NET senza frontend né client mobile); docker, backend-email, feature-workflow (in `.claude/rules-optional/`)
- **Moduli opzionali attivati:** `backend-infra.md` (2026-12-27), per la cache del pacchetto `TinyAppEngine.Caching`; le parti su RabbitMQ, outbox ed eventi non sono in uso.

## Progetto
- **Profilo:** standard (dichiarato dall'utente, 2026-12-26)

## Generale
- Definire il plan e registrarlo come issue padre su GitHub, con i passi come sub-issue (`workflow.md` §6, punto 15)
- Il plan va seguito step by step: ogni step richiede un OK esplicito prima di procedere
- Git secondo `core.md` §5c e `git-flusso.md`: branch di lavoro e commit locali senza conferma; `push`, PR, tag e rilasci solo con il via dell'utente (anche tramite le skill `/kit:pull-request` e `/kit:consegna`), mai push diretto su `main` o `develop`; il merge delle PR resta all'utente, salvo la sincronizzazione `main` → `develop`; i branch di lavoro si cancellano solo dopo aver verificato che la PR è mergiata
- Unit test e integration test
- Pattern Async/Await e Dependency Injection (la Unit of Work è opzionale, vedi "Scelte di progetto (engine v2)")
- Aggiungere commenti in inglese ai metodi pubblici, se presenti nel codice in italiano o totalmente assenti, aggiungere i commenti in inglese corrispondenti.
- Per i DTO preferire i `record` alle classi

## Sicurezza
- Considerare sempre la sicurezza: prevenire le vulnerabilità OWASP Top 10 (injection, broken access control, ecc.)
- Proteggere da injection: SQL/NoSQL (query parametrizzate, mai concatenare input), command, LDAP, XSS, header/log injection, path traversal, SSRF, deserializzazione non sicura
- Validare e sanificare ogni input esterno (anche header, query string, route, body)
- Mai esporre dettagli interni (stack trace, messaggi di eccezione) nelle risposte fuori da Development
- Nessun segreto o credenziale nel codice o nei log; confronti di credenziali a tempo costante
- Usare solo API crittografiche moderne e non obsolete
- Tenere i pacchetti NuGet privi di vulnerabilità note (`dotnet list package --vulnerable --include-transitive`)
- Ogni modifica che tocca input, autenticazione o dati va verificata con test di sicurezza (es. input malevoli)

## Qualità del codice
- Seguire i principi SOLID
- Seguire le convenzioni di codifica e gli standard del progetto, inclusi i naming convention, la formattazione, le regole di stile e le best practice del linguaggio utilizzato
- Manutenibile e leggibile
- Nullable reference types abilitati
- Evitare astrazioni non necessarie e overengineering
- Privilegiare la semplicità ogni volta che è possibile

## Scelte di progetto (engine v2)
- **Piano corrente:** issue padre #101 su GitHub, con le sub-issue come passi (`PIANO_ENGINE_V2.md` e `CHECKLIST.md` migrati nelle issue e rimossi il 2026-11-26). Le motivazioni della v2 stanno in `docs/adr/0001-refactoring-di-appengine-in-engine.md`.
- **Git flow:** con `develop` come branch di integrazione; `feature/*` partono da `develop`, `hotfix` da `main`.
- **Versioni di .NET:** solo SDK e target framework LTS (oggi .NET 10); mai STS o preview.
- **Livello ASVS:** 2.
- **Lingua della documentazione:** italiano (README e CHANGELOG); commenti XML in inglese.
- **Repository e Unit of Work:** non sono il pattern di default; vivono in pacchetti opzionali e separati. Il repository non salva mai.
- **Libreria dei risultati:** `OperationResults` di Minerva (dipendenza NuGet, versione fissa).
- **Esposizione OpenAPI:** solo in Development di default.
- **Cache:** FusionCache; L1 in memoria nel pacchetto opzionale `TinyAppEngine.Caching`, L2 Redis con backplane nel pacchetto opzionale `TinyAppEngine.Caching.Redis` (entrambi fuori dal metapacchetto); si espongono i tipi di FusionCache; `HybridCache` attivabile a richiesta con `AsHybridCache` (issue #243). Piano: issue #235. Decisione dell'utente (2026-12-27).
- **Test di integrazione:** SQLite in memoria; mai EF Core InMemory (deroga motivata in «Eccezioni alle regole globali»).
- **Regole MUST del backend (`backend.md`):** si applicano a tutto il codice, anche a quello esistente, in una fase dedicata del piano (Fase N, issue #101); lo spostamento di file delle altre fasi non le applica di iniziativa.
- **Fine riga:** gestite da `.gitattributes` (`git-flusso.md`).

## Eccezioni alle regole globali
<!-- Ogni deroga va motivata. Se vuota, vale tutto il resto. -->
- **Integration test su SQLite in memoria (deroga a `core.md` §4):** i test di integrazione dell'engine usano SQLite in memoria invece di un database reale dello stesso motore del progetto, perché l'engine è una libreria senza un motore database proprio e i test devono restare veloci e senza server. Mai EF Core InMemory. Quando entreranno concorrenza, multi-tenancy e vincoli unique si pianifica anche un set ridotto su un motore reale (SQL Server o PostgreSQL, da chiedere in quel momento).
- **Classi di configurazione (deroga a `backend.md` §3):** le classi `*Settings` (in `Options/`) restano `class` mutabili, e non `record` come le Options. Motivo: sono già in uso e vengono associati da `IConfiguration` con `Bind` e `Configure<T>`; il passaggio a `record` cambierebbe il binding senza un vantaggio concreto. Decisione dell'utente (2026-11-06). Il resto delle Options resta soggetto alla regola.
- **DTO nei test (deroga a `backend.md` §2, «Cartelle `Requests/` e `Responses/`»):** i tipi di supporto dei test (es. `PersonDto`, `TagReadDto`) restano annidati e `sealed` nei file di test, senza cartelle `Requests/` e `Responses/`: sono usati da un solo test e spostarli li renderebbe visibili a tutto il progetto di test. Decisione dell'utente (2026-11-06).
- **Test su Redis vero saltati senza server (deroga a `qualita.md` §4, «Scorciatoie vietate»):** i test marcati `RealRedisFact` risultano saltati, con il motivo, quando la variabile `TestRedis__Host` manca. Motivo: Redis non c'è su tutti i PC né nella CI, e il fallimento bloccherebbe build e pubblicazione. Si eseguono con `TestRedis__Host` e `TestRedis__Password` (facoltative `TestRedis__Port` e `TestRedis__UseTls`). Decisione dell'utente (2026-12-27).
- **Test su SQL Server e PostgreSQL veri saltati senza server (deroga a `qualita.md` §4, «Scorciatoie vietate»):** come per Redis, i test `SqlServerFact` e `PostgreSqlFact` risultano saltati quando mancano `TestSqlServer__ConnectionString` o `TestPostgreSql__ConnectionString`. Decisione dell'utente (2026-12-29).
- **Interceptor EF Core (criterio di `backend.md` §2, «Service e interfacce»):** gli interceptor (`SaveChangesInterceptor`) sono estensioni di EF Core, non service: restano classi concrete senza interfaccia. Decisione dell'utente (2026-11-06).
- **Classi estensibili non `sealed` (deroga a `backend.md` §3):** `Repository<TEntity, TKey, TDbContext>` e `JwtBearerService` restano aperte all'estensione (membri `virtual` e `protected`); tutte le altre classi pubbliche sono `sealed`. Decisione dell'utente (2026-12-27).
<!-- Integrazione GitHub: riga fissa letta dal hook guard-commands (git-flusso.md, «Integrazione GitHub: operazioni consentite e GitHub CLI»). GitHub CLI installata e autenticata; registrata il 2026-11-26. -->

- **Errori di validazione con stato 422 (deroga a `backend-app.md` §4.1 e `contratto.md` §1):** la validazione dei campi risponde `422`, non `400`; il `400` resta per la richiesta malformata. Motivo: è il comportamento già in uso nei filtri di validazione dell'engine. Decisione dell'utente (2026-12-24).
- **Pagine con `PaginatedList<T>` (deroga a `contratto.md` §2, «Paginazione»):** il risultato paginato è il `PaginatedList<T>` di `OperationResultTools` (`pageIndex` da zero, senza `pageNumber`), non `{ items, totalCount, pageNumber, pageSize }`. La query resta `pageNumber` da 1. Motivo: un solo tipo di pagina tra `EFCore` e `Results`. Decisione dell'utente (2026-12-24).
- **GitHub CLI (gh) installata:** sì (2026-11-26)
- **Moduli di sicurezza divisi:** i rimandi alle sezioni di sicurezza vanno letti nei file `security.md` (segreti e principi minimi), `security-avanzata.md` (progettazione sicura, crittografia, test di input, supply chain), `security-strutturato.md` (ASVS, incidenti, test automatici, dati) e `security-backend.md` (backend).
