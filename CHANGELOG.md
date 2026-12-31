# Changelog

Registro degli interventi sul progetto, uno per intervento, con i giorni più recenti in alto.

## 2026-12-31

### Rilascio 6.1.0

**Aggiunto:**

- nuovo pacchetto `TinyAppEngine.HealthChecks` 1.0: endpoint di liveness e readiness, controllo del database e API key opzionale;
- nuovo pacchetto `TinyAppEngine.CorrelationId` 1.0: identificativo di richiesta in risposta e nei log;
- nuovo pacchetto `TinyAppEngine.Idempotency` 1.0: una sola esecuzione per le richieste ripetute con `Idempotency-Key`;
- nuovo pacchetto `TinyAppEngine.Idempotency.Redis` 1.0: chiavi di idempotenza condivise tra più istanze;
- controllo di salute di Redis in `TinyAppEngine.Caching.Redis`.

**Corretto:**

- `TinyAppEngine.EFCore`: il `422` per una chiave rifiutata dal CRUD ha `errors` sul campo della chiave, come dichiarato in OpenAPI.

I pacchetti nuovi sono opzionali: `TinyAppEngine` non cambia e 6.1.0 è il numero del rilascio del repository.

---

### Documentazione allineata prima del rilascio

**Perché:** il README di HealthChecks non aveva le sezioni finali e la struttura del repository non segnava tre pacchetti opzionali.

**Cosa:**

- sezioni «Compatibilità» e «Licenza» e separatori nel README di HealthChecks;
- `Auth.Identity`, `Auth.Keycloak` e `Permissions` indicati come opzionali in `docs/sviluppo.md`.

**Dove:** `src/AppEngine.HealthChecks/README.md`, `docs/sviluppo.md`.

**Verifica:** link dei file markdown controllati.

---

### Avviso sulle versioni 1.x

**Perché:** chi parte oggi non deve usare le versioni 1.x.

**Cosa:** il README le sconsiglia per i quattro pacchetti che le hanno e rimanda alla guida di migrazione.

**Dove:** `README.md`.

**Verifica:** testo e link controllati.

---

### Progetti raggruppati nella soluzione

**Perché:** con 25 pacchetti non si distingueva cosa porta con sé il metapacchetto.

**Cosa:** cartelle di soluzione `metapackage` e `optional`; nessun file spostato.

**Dove:** `AppEngine.slnx`, `docs/sviluppo.md`.

**Verifica:** restore e build della soluzione, test di architettura superati.

---

### README principale più breve

**Perché:** le tabelle dei pacchetti occupavano gran parte del README.

**Cosa:** una sola tabella per area con i link ai README; le descrizioni passano in un elenco a parte; tolte le ripetizioni.

**Dove:** `README.md`, `docs/pacchetti.md`, `docs/metapacchetto.md`.

**Verifica:** tutti i pacchetti presenti e link ai file controllati.

---

### Il banner principale mostra tutti i pacchetti

**Perché:** mancavano le icone dei quattro pacchetti nuovi.

**Cosa:** il banner riporta le 25 icone, nell'ordine delle tabelle del README.

**Dove:** `docs/images/banner.png`.

**Verifica:** immagine controllata a vista.

---

### Il 422 sulla chiave ha la forma dichiarata in OpenAPI

**Perché:** il rifiuto di una chiave non indirizzabile non aveva `errors`, quindi un client generato non trovava messaggi per campo.

**Cosa:** `POST` del CRUD generico risponde con `errors` sul campo della chiave, nel formato scelto con `ConfigureValidation`.

**Dove:** `src/AppEngine.EFCore/`, `tests/AppEngine.EFCore.Tests/`.

**Verifica:** test visto fallire prima della correzione, build Release senza avvisi e tutti i test superati.

---

### L'idempotenza va dopo l'autorizzazione

**Perché:** con il middleware prima di `UseAuthorization` un 403 veniva salvato e ripetuto anche dopo aver ottenuto il permesso, e una risposta salvata veniva restituita anche dopo averlo perso.

**Cosa:** in quella posizione le richieste agli endpoint che richiedono autorizzazione vanno in errore, senza essere eseguite.

**Dove:** `src/AppEngine.Idempotency/`, `tests/AppEngine.Idempotency.Tests/`.

**Verifica:** test visti fallire prima della correzione, build Release senza avvisi e tutti i test superati.

---

### L'attributo di idempotenza da solo ferma l'avvio sulle minimal API

**Perché:** con `[EngineIdempotency]` su un handler minimal API e il middleware prima dell'autenticazione, le richieste ripetute venivano rieseguite senza errori.

**Cosa:** su un endpoint minimal API serve `WithEngineIdempotency()`, altrimenti l'applicazione non parte. Sui controller l'attributo resta invariato.

**Dove:** `src/AppEngine.Idempotency/`, `tests/AppEngine.Idempotency.Tests/`.

**Verifica:** test che riproduce il caso, build Release senza avvisi e tutti i test superati.

---

### Il controllo dell'API salta i pacchetti non rilasciati

**Perché:** un pacchetto presente in `develop` ma non ancora su `main` non ha utenti, eppure una rinomina prima del primo rilascio fermava la PR.

**Cosa:** `.github/scripts/check-public-api.sh` confronta solo i pacchetti che su `main` hanno un `version.json`.

**Verifica:** script eseguito in locale rispetto a `origin/develop` e `origin/main`.

---

### Nuovo pacchetto TinyAppEngine.Idempotency.Redis

**Perché:** con più istanze le chiavi di idempotenza devono stare in un archivio condiviso (#368).

**Cosa:**

- `AddEngineRedisIdempotencyStore`, con la connessione dalla sezione `Redis`;
- prenotazione atomica di breve durata, rinnovata finché l'istanza è viva;
- quota per utente in byte; nuove impostazioni `Idempotency:KeyPrefix` (obbligatoria con Redis) e `Idempotency:ReservationSeconds`;
- l'impostazione della quota si chiama `MaxStoredBytesPerUser`.

**Dove:** `src/AppEngine.Idempotency.Redis/`, `tests/AppEngine.Idempotency.Redis.Tests/`, `.github/workflows/publish_idempotency_redis.yml`, `README.md`, `docs/`.

**Verifica:** build Release senza avvisi, tutti i test superati; quelli su Redis eseguiti con Garnet in locale.

---

### Gli health check richiedono la loro registrazione

**Perché:** con il solo `AddHealthChecks()` la sezione `HealthChecks` non veniva letta e una chiave di accesso configurata era ignorata senza errori.

**Cosa:** `MapEngineHealthChecks` ferma l'avvio se manca `AddEngineHealthChecks`.

**Dove:** `src/AppEngine.HealthChecks/`, `tests/AppEngine.HealthChecks.Tests/`.

**Verifica:** test che riproduce il caso, build Release senza avvisi e tutti i test superati.

---

### Gli health check rispettano i requisiti aggiunti come metadata

**Perché:** un'autorizzazione chiesta con `IAuthorizationRequirementData` veniva annullata e gli endpoint restavano pubblici.

**Cosa:** `MapEngineHealthChecks` non aggiunge l'accesso anonimo quando trova quel tipo di requisito.

**Dove:** `src/AppEngine.HealthChecks/`, `tests/AppEngine.HealthChecks.Tests/`.

**Verifica:** test che riproduce il caso, build Release senza avvisi e tutti i test superati.

---

### Nuovo pacchetto TinyAppEngine.Idempotency

**Perché:** una richiesta ripetuta, dopo un timeout o un doppio invio, non deve eseguire due volte l'operazione (#367).

**Cosa:**

- `AddEngineIdempotency`, `UseEngineIdempotency`, `WithEngineIdempotency()` e l'attributo `[EngineIdempotency]`;
- chiave `Idempotency-Key` valida per utente, host, metodo e percorso, più i claim (`ScopeClaimTypes`) e le intestazioni (`ScopeHeaderNames`) configurati, per separare i tenant; 422 se cambia la richiesta, 409 se la prima è ancora in corso, 503 se l'archivio non si può usare;
- risposte sotto 500 salvate, salvo 408, 409, 425 e 429; durata, limiti, claim dell'utente e intestazioni ripetute nella sezione `Idempotency`;
- `GET`, `HEAD`, `OPTIONS` e `TRACE` non sono mai deduplicati, e senza il middleware un endpoint marcato ferma l'avvio;
- archivio in memoria dietro `IIdempotencyStore`, con una quota per utente (`MaxStoredBytesPerUser`), così un utente non blocca gli altri.

**Dove:** `src/AppEngine.Idempotency/`, `tests/AppEngine.Idempotency.Tests/`, `.github/workflows/publish_idempotency.yml`, `README.md`, `docs/`.

**Verifica:** build Release senza avvisi, tutti i test superati.

---

### Nuovo pacchetto TinyAppEngine.CorrelationId

**Perché:** per collegare i log di una stessa richiesta, anche tra più servizi (#366).

**Cosa:**

- `AddEngineCorrelationId` e `UseEngineCorrelationId`, con `GetCorrelationId()`;
- intestazione `X-Correlation-Id` (`CorrelationId:HeaderName`), restituita in risposta e aggiunta allo scope dei log;
- valore del client mantenuto solo se unico, di al massimo 128 caratteri tra lettere, numeri, `-`, `_`, `.`; altrimenti generato.

**Dove:** `src/AppEngine.CorrelationId/`, `tests/AppEngine.CorrelationId.Tests/`, `.github/workflows/publish_correlationid.yml`, `README.md`, `docs/`.

**Verifica:** build Release senza avvisi, tutti i test superati.

---

### Controllo di salute di Redis

**Perché:** la readiness deve dire se Redis risponde, senza togliere traffico all'applicazione, che continua con la cache in memoria (#365).

**Cosa:**

- `AddEngineRedisCheck` in `TinyAppEngine.Caching.Redis`, con stato `Degraded` se il server non risponde;
- tempo massimo `Redis:HealthCheckTimeoutSeconds` (5 secondi), validato all'avvio.

**Dove:** `src/AppEngine.Caching.Redis/`, `tests/AppEngine.Caching.Redis.Tests/`, `README.md`.

**Verifica:** build Release senza avvisi, tutti i test superati; quelli che richiedono un Redis vero sono saltati.

---

### Nuovo pacchetto TinyAppEngine.HealthChecks

**Perché:** le applicazioni in container hanno bisogno di endpoint di liveness e readiness uniformi (#364).

**Cosa:**

- `AddEngineHealthChecks` e `MapEngineHealthChecks`, con `/health/live` e `/health/ready`;
- `AddEngineDatabaseCheck<TContext>`, con un tempo massimo;
- risposta con il solo stato; endpoint anonimi, salvo `AllowAnonymous` a `false`;
- API key opzionale su `/health/ready` (`ApiKey`, `ApiKeyHeader`), di almeno 32 caratteri e confrontata a tempo costante;
- le policy aggiunte da codice o da un gruppo valgono anche con l'accesso anonimo; risposte escluse dall'output cache;
- valori letti dalla sezione `HealthChecks`, validati all'avvio.

**Dove:** `src/AppEngine.HealthChecks/`, `tests/AppEngine.HealthChecks.Tests/`, `Directory.Packages.props`, `.github/workflows/publish_healthchecks.yml`, `README.md`, `docs/`.

**Verifica:** build Release senza avvisi, tutti i test superati, formattazione pulita, nessun pacchetto vulnerabile.

---

## 2026-12-30

### FusionCache 2.11.0 e raggruppamento in Dependabot

**Perché:** i pacchetti FusionCache richiedono la stessa versione e Dependabot apriva una PR per ciascuno (#357).

**Cosa:**

- i quattro pacchetti `ZiggyCreatures.FusionCache*` passano da 2.10.0 a 2.11.0 (MIT);
- Dependabot li raggruppa in una sola PR e non propone più versioni maggiori di `Microsoft.Extensions.*`.

**Dove:** `Directory.Packages.props`, lock file, README di `Caching` e `Caching.Redis`, `.github/dependabot.yml`.

**Verifica:** build senza warning, `dotnet test` e `dotnet format` puliti, nessun pacchetto vulnerabile. I test che richiedono un server reale risultano ignorati.

---

### Deroga sul 422 non più necessaria

**Perché:** le regole aggiornate prevedono già il `422` per la validazione con i tipi di AppEngine o con `TinyAppEngine.Validations`.

**Cosa:** tolta da `CLAUDE.md` la voce «Errori di validazione con stato 422»; il comportamento non cambia.

---

### Regole del progetto allineate al template

**Perché:** il template del kit ha regole più recenti sulla libreria di gestione degli errori.

**Cosa:**

- `backend.md`, `backend-app.md`, `backend-architecture.md`, `contratto.md` e `workflow.md`: la libreria dei risultati dipende dal riferimento a `TinyAppEngine.Results.Abstractions`;
- `CLAUDE.md`: data delle regole copiate.

**Verifica:** confronto con il template senza differenze nei file di regole; nessun codice modificato.

---

### Rilascio 6.0.0

**Aggiunto:**

- nuovo pacchetto `TinyAppEngine.Results.Abstractions` 1.0: `Result`, `Result<T>` e `PaginatedList<T>`, senza dipendenze da ASP.NET Core;
- `ToActionResult` in `Results`, per usare i risultati anche nei controller MVC.

**Modificato:**

- **Rottura:** `TinyAppEngine` 6.0 usa i nuovi tipi di risultato al posto di `OperationResultTools`, che nessun pacchetto di AppEngine porta più;
- **Rottura:** `Results` 2.0, `Permissions` 2.0, `Licensing` 2.0, `EFCore` 5.0 ed `EFCore.Repositories` 3.0 passano ai nuovi tipi;
- **Rottura:** nelle risposte paginate `pageIndex` (da zero) diventa `pageNumber` (da 1), anche nel JSON;
- i passaggi sono nella [guida di migrazione](docs/migrazione-v2.md#da-tinyappengine-5x-a-60).

---

### Successo senza contenuto e tipi valore

**Perché:** con un tipo valore un successo senza contenuto rispondeva 200 con `0` o `false` invece di 204.

**Cosa:** dopo `Map` o la conversione di `Result.Ok()` in `Result<T>`, `TryGetContent` restituisce `false` e la risposta è 204; `Content` si legge ancora come il valore predefinito del tipo.

**Dove:** `src/AppEngine.Results.Abstractions/`, `src/AppEngine.Results/` e i relativi test.

**Verifica:** test prima rossi e poi verdi; build senza warning, `dotnet test` e `dotnet format` puliti.

---

### TinyAppEngine 6.0: addio a OperationResultTools

**Perché:** chiudere la sostituzione della libreria di Marco Minerva (#339, #345).

**Cosa:**

- **Rottura:** il metapacchetto `TinyAppEngine` 6.0 porta i nuovi tipi di risultato; le modifiche sono nella [guida di migrazione](docs/migrazione-v2.md#da-tinyappengine-5x-a-60);
- tolti `OperationResultTools` da `Directory.Packages.props` e da Dependabot;
- un test di architettura ne impedisce il ritorno, anche come dipendenza transitiva;
- allineati README, guide, banner e `CLAUDE.md`.

**Dove:** `Directory.Packages.props`, `src/AppEngine/`, `docs/`, `README.md`, `tests/AppEngine.ArchitectureTests/`.

**Verifica:** build senza warning, `dotnet test` e `dotnet format` puliti, nessun pacchetto vulnerabile.

---

### Licensing 2.0

**Perché:** togliere la libreria di Marco Minerva dall'ultimo pacchetto che la usava (#339, #344).

**Cosa:**

- **Rottura:** `ILicenseAdminService` restituisce i `Result` di `TinyAppEngine.Results.Abstractions`: `FailureReasons.ClientError`, `ItemNotFound` e `Conflict` diventano `FailureReason.Validation`, `NotFound` e `Conflict`;
- gli stati HTTP restano 422, 404 e 409;
- nessun pacchetto di AppEngine dipende più da `OperationResultTools`.

**Dove:** `src/AppEngine.Licensing/`, `tests/AppEngine.Licensing.Tests/`, test di architettura.

**Verifica:** build senza warning, `dotnet test` e `dotnet format` puliti, nessun pacchetto vulnerabile.

---

### EFCore 5.0 ed EFCore.Repositories 3.0

**Perché:** togliere la libreria di Marco Minerva anche dall'accesso ai dati (#339, #343).

**Cosa:**

- **Rottura:** il CRUD generico e `GetPagedAsync` restituiscono il `PaginatedList<T>` di `TinyAppEngine.Results.Abstractions`: `pageIndex` (da zero) diventa `pageNumber` (da 1), anche nel JSON;
- i due pacchetti non dipendono più da `OperationResultTools`; resta da migrare solo `Licensing`.

**Dove:** `src/AppEngine.EFCore/`, `src/AppEngine.EFCore.Repositories/`, i test del CRUD, dei repository e di architettura.

**Verifica:** build senza warning, `dotnet test` e `dotnet format` puliti, nessun pacchetto vulnerabile.

---

### Results per i controller MVC

**Perché:** usare i risultati anche nei controller, rispettando le impostazioni di MVC (#339, #342).

**Cosa:** `ToActionResult` converte `Result` e `Result<T>` con gli stessi stati e chiavi delle minimal API. Con `ErrorResponseFormat.List` gli errori di validazione escono sempre in JSON.

**Dove:** `src/AppEngine.Results/`, `tests/AppEngine.Results.Tests/`.

**Verifica:** build senza warning, `dotnet test` e `dotnet format` puliti.

---

### Results 2.0 e Permissions 2.0

**Perché:** togliere la libreria di Marco Minerva dalla conversione in risposte HTTP (#339, #341).

**Cosa:**

- **Rottura:** `TinyAppEngine.Results` 2.0 converte i tipi di `Results.Abstractions`; le opzioni diventano `ApiResultOptions`. Stati, header e corpo delle risposte restano gli stessi;
- **Rottura:** `TinyAppEngine.Permissions` 2.0 restituisce i nuovi tipi e negli elenchi `pageIndex` (da zero) diventa `pageNumber` (da 1);
- i fallimenti non possono più portare un contenuto.

**Dove:** `src/AppEngine.Results/`, `src/AppEngine.Permissions/`, i loro test, `Directory.Packages.props`, `docs/dipendenze.md`.

**Verifica:** build senza warning, `dotnet test` e `dotnet format` puliti.

**Note:** `EFCore`, `EFCore.Repositories` e `Licensing` usano ancora `OperationResultTools`: non pubblicare finché non sono migrati.

---

### Pacchetto Results.Abstractions

**Perché:** sostituire la libreria di Marco Minerva con tipi propri, usabili anche in un dominio senza ASP.NET Core (#339, #340).

**Cosa:** nuovo pacchetto `TinyAppEngine.Results.Abstractions` 1.0, senza dipendenze, con `Result`, `Result<T>`, `FailureReason`, `ValidationError`, `PaginatedList<T>` e i contenuti file. Gli altri pacchetti usano ancora `OperationResultTools`.

**Dove:** `src/AppEngine.Results.Abstractions/`, `tests/AppEngine.Results.Abstractions.Tests/`, workflow di pubblicazione, `README.md`, `docs/sviluppo.md`.

**Verifica:** build senza warning, `dotnet test` e `dotnet format` puliti.

---

### Rilascio 5.0.0

**Aggiunto:**

- nuovo pacchetto `TinyAppEngine.Licensing` 1.0: piani, licenze di aziende e utenti, posti e quote;
- nuovi pacchetti `Permissions`, `Security` (nel metapacchetto), `Auth.Keycloak` e `Auth.Identity`;
- un database per tenant in `Permissions` 1.1 e blocco di riga su SQL Server e PostgreSQL in `EFCore` 4.1;
- multi-tenancy facoltativa, concorrenza ottimistica nel CRUD generico e `ExecuteInTransactionAsync`.

**Modificato:**

- **Rottura:** `TinyAppEngine` 5.0 rimuove `CollectionExtensions.ToListAsync` e `DateTimeOffset.ToDateOnly()` restituisce la data scritta nel valore;
- **Rottura:** `Serialization` 3.0 legge come UTC le date senza offset e HTTP JSON omette solo i valori `null`;
- **Rottura:** `Auth` 3.0 richiede `ExpirationTime`, `OpenApi` 3.0 le credenziali di Swagger con l'autenticazione attiva e `Localization` 3.0 accetta solo fusi IANA;
- i passaggi sono nella [guida di migrazione](docs/migrazione-v2.md).

**Corretto:** CRUD generico (chiavi, duplicati, `Location`), schema OpenAPI e date di sunset, mappatura delle route, flag degli enum, sequenze differite, transazioni fallite, amministrazione dei permessi e percorsi SQLite relativi.

**Sicurezza:** scadenza del token obbligatoria, password di Swagger UI, nome utente nei log, controllo delle funzioni sugli hub e nome del database richiesto con SQL Server.

---

### Licenze con un percorso SQLite relativo

**Perché:** con un percorso relativo e la connessione della richiesta già aperta, le licenze si fermavano con un errore (issue #333).

**Cosa:** il file del database si legge dalla stringa di connessione, come nei permessi.

**Dove:** `src/AppEngine.Licensing`, `tests/AppEngine.Licensing.Tests`.

**Verifica:** test visto fallire prima della correzione; build e tutti i test verdi.

---

### Chiave della cache dei permessi con SQLite

**Perché:** con un percorso relativo la chiave cambiava tra connessione aperta e chiusa: l'amministrazione si fermava con un errore e una revoca poteva non svuotare la cache.

**Cosa:** il file del database si legge dalla stringa di connessione.

**Dove:** `src/AppEngine.Permissions`, `tests/AppEngine.Permissions.Tests`.

**Verifica:** tre test visti fallire prima della correzione; build e tutti i test verdi.

---

### Licenze su hub SignalR e connessione condivisa

**Perché:** sui metodi di un hub `RequireFeature` non veniva applicato, e con una `DbConnection` registrata nella DI consumi e posti finivano nella transazione di chi chiama.
**Cosa:** un filtro di SignalR controlla la funzione richiesta dai metodi (`ERROR_FEATURE_NOT_INCLUDED`); con la connessione condivisa si usa uno scope nuovo.
**Dove:** `src/AppEngine.Licensing`, `tests/AppEngine.Licensing.Tests`.
**Verifica:** test visti fallire prima della correzione.

---

### Amministrazione dei permessi e schema per tenant

**Perché:** con una factory e lo schema scelto per richiesta, il contesto di un nuovo scope poteva avere un modello diverso, con la stessa chiave del database.
**Cosa:** oltre alla chiave si confronta il modello EF: se cambia, l'amministrazione genera `InvalidOperationException` senza scrivere.
**Dove:** `src/AppEngine.Permissions`.
**Verifica:** test visto fallire prima della modifica.

---

### Correzioni al blocco delle righe

**Perché:** un'entità già tracciata poteva restare con valori vecchi (chiave uguale solo per il database, dati owned), con `NoTracking` le modifiche si perdevano e con `Serializable` la pre-lettura poteva portare a un deadlock.
**Cosa:** l'entità già tracciata è riconosciuta per istanza e riletta con i dati owned; la lettura con blocco traccia sempre; con `RepeatableRead` e `Serializable` su SQL Server la pre-lettura rilascia subito il suo blocco.
**Dove:** `src/AppEngine.EFCore/Locking`, `tests/AppEngine.EFCore.Locking.Tests`.
**Verifica:** test su SQLite, 5 visti fallire prima della correzione; per il blocco di `Serializable` è verificato solo il testo SQL.
**Note:** gli scenari su SQL Server e PostgreSQL restano da eseguire su un server vero.

---

## 2026-12-29

### Nome del database richiesto con SQL Server

**Perché:** senza il nome nella stringa di connessione il database risultava diverso a connessione chiusa e aperta, e una voce di cache dei permessi poteva non essere rimossa.

**Cosa:** `Permissions` e `Licensing` richiedono `Initial Catalog` o `Database` con SQL Server, e segnalano l'errore se manca.

**Dove:** `src/AppEngine.Permissions`, `src/AppEngine.Licensing` e i relativi test.

**Verifica:** test sul nome mancante visti fallire prima della correzione; il comportamento a connessione aperta non è stato provato su un SQL Server vero.

---

### Documentazione della concorrenza in un file dedicato

**Perché:** ottimistica e pessimistica erano sparse nel README di `EFCore`.

**Cosa:** nuovo `docs/concorrenza.md` con confronto, esempio e limiti; nel README di `EFCore` resta un riepilogo con il collegamento.

**Dove:** `docs/`, `src/AppEngine.EFCore/README.md`, `README.md`.

**Verifica:** collegamenti relativi controllati; quelli assoluti verso `main` funzionano dopo il merge.

---

### Correzioni dopo la revisione di blocco di riga, permessi e licenze

**Perché:** la revisione ha trovato casi in cui modifiche, posti, quote o scritture andavano persi o finivano altrove.

**Cosa:**

- `FindForUpdateAsync` traccia l'entità anche con un contesto `NoTracking` e rilegge l'istanza già tracciata qualunque sia il tipo della chiave;
- l'amministrazione di permessi e licenze segue le factory del `DbContext`;
- la riduzione dei posti non può scendere sotto quelli assegnati nel frattempo;
- un identificativo che differisce solo per le maiuscole non condivide il posto;
- `ConsumeQuota` restituisce l'unità anche con `Forbid` e `Challenge`.

**Dove:** `src/AppEngine.EFCore`, `src/AppEngine.Permissions`, `src/AppEngine.Licensing` e i relativi test.

**Verifica:** test per ogni difetto, visti fallire prima della correzione (salvo quello sulla factory delle licenze, gemello di quello dei permessi); blocco di riga provato su PostgreSQL.

---

### Pacchetto delle licenze

**Perché:** servono licenze per aziende e singoli utenti, con quello che il piano permette di usare.

**Cosa:** nuovo pacchetto opzionale `TinyAppEngine.Licensing` 1.0: piani con funzioni e quote, validità, posti, tetto per utente, `RequireFeature`, `ConsumeQuota` e servizi.

**Dove:** `src/AppEngine.Licensing`, `tests/AppEngine.Licensing.Tests`, `.github/workflows/publish_licensing.yml`.

**Verifica:** 31 test, compresa la concorrenza di posti e quote su PostgreSQL 19; SQL Server non provato.

---

### Permessi con un database per tenant

**Perché:** la cache non distingueva i database e l'amministrazione, creando un contesto in uno scope nuovo, poteva perdere la scelta del database fatta per la richiesta.

**Cosa:** chiavi di cache separate per database, amministrazione sul database della richiesta, `IPermissionDatabaseKey` per i casi che la connessione non distingue; `TinyAppEngine.Permissions` 1.1.

**Note:** le chiavi di cache cambiano formato: con la cache distribuita, dopo l'aggiornamento vanno riavviate tutte le istanze o svuotata la cache, altrimenti le revoche non raggiungono quelle vecchie.

**Dove:** `src/AppEngine.Permissions`.

**Verifica:** test con due database SQLite, visti fallire prima della modifica.

---

### Blocco delle righe in lettura

**Perché:** la sola concorrenza ottimistica costringe a ripetere l'operazione quando la stessa riga cambia spesso.

**Cosa:** `FindForUpdateAsync<TEntity>` blocca la riga fino alla fine della transazione, su SQL Server e PostgreSQL, rispettando i filtri; `TinyAppEngine.EFCore` 4.1.

**Dove:** `src/AppEngine.EFCore/Locking`, `tests/AppEngine.EFCore.Locking.Tests`.

**Verifica:** test sul SQL generato; scenari di blocco eseguiti su PostgreSQL 19.

**Note:** i test su SQL Server non sono stati eseguiti (server non disponibile).

---

### Location del CRUD generico con chiavi di tipo data

**Perché:** con una chiave di tipo data o orario il `Location` della `POST` non si poteva leggere o perdeva precisione, e una chiave generata o fortemente tipizzata con `/` superava il controllo.

**Cosa:** date e orari sono scritti in formato ISO 8601; il controllo sulla chiave avviene dopo `Add` e vale per ogni tipo di chiave.

**Dove:** `src/AppEngine.EFCore`.

**Verifica:** test di integrazione, 6 visti fallire prima della correzione.

---

### Data e ora dallo stesso orologio

**Perché:** senza fuso `ToDateOnly` convertiva in UTC e `ToTimeOnly` usava l'ora del valore, e la coppia poteva indicare un istante diverso.

**Cosa:** `ToDateOnly()` usa la data del valore; la modifica fa parte di `TinyAppEngine` 5.0.

**Dove:** `src/AppEngine`, `docs/migrazione-v2.md`.

**Verifica:** test su data e ora dello stesso valore, visto fallire prima della correzione.

**Note:** per la data in UTC si indica `TimeZoneInfo.Utc`.

---

### Zero e false non più omessi dalle risposte

**Perché:** con `AddHttpJsonOptions()` un valore `0`, `false` o il primo valore di un enum spariva dal JSON, e il client non lo distingueva da un valore assente.

**Cosa:** si omettono solo i `null`, oltre ai `JsonElement`, agli `ImmutableArray` e agli `ArraySegment` non assegnati, che non si possono scrivere, anche con un `JsonSerializerContext` aggiunto dopo; la modifica fa parte di `TinyAppEngine.Serialization` 3.0.

**Dove:** `src/AppEngine.Serialization`, `docs/migrazione-v2.md`.

**Verifica:** test sulle opzioni registrate, visto fallire prima della correzione.

**Note:** le risposte contengono più campi di prima.

---

### Date senza offset lette come UTC

**Perché:** `UtcDateTimeConverter` interpretava una data senza offset come ora locale del server, ma in scrittura la trattava come UTC.

**Cosa:** la data senza offset è letta come UTC; `TinyAppEngine.Serialization` passa alla versione 3.0.

**Dove:** `src/AppEngine.Serialization`, `docs/migrazione-v2.md`.

**Verifica:** test di lettura senza offset, visto fallire prima della correzione su un server con fuso diverso da UTC.

**Note:** cambia il comportamento per chi invia l'ora locale senza offset.

---

### Rimosso ToListAsync dalle estensioni delle collezioni

**Perché:** con `using AppEngine.Extensions;` la chiamata `ToListAsync()` su un `IAsyncEnumerable<T>` non compilava, per via del metodo identico di .NET 10.

**Cosa:** `CollectionExtensions.ToListAsync` è rimosso; `TinyAppEngine` passa alla versione 5.0.

**Dove:** `src/AppEngine`, `docs/metapacchetto.md`, `docs/migrazione-v2.md`.

**Verifica:** test che chiama il metodo con il namespace importato, visto fallire con `CS0121` prima della rimozione.

**Note:** rottura dell'API pubblica; vedi la guida di migrazione.

---

### Sorgenti dei pacchetti nell'esempio di installazione

**Perché:** chi usa il feed BaGet in Visual Studio vuole vedere insieme i pacchetti di tutte le sorgenti.

**Cosa:** l'esempio di `nuget.config` riporta la sezione `activePackageSource` e indica la voce **All** di Visual Studio.

**Dove:** `docs/installazione.md`.

**Note:** per la documentazione di NuGet la sezione vale solo per le versioni 2.x; l'effetto in Visual Studio non è stato provato.

---

### Chiavi non indirizzabili nel CRUD generico

**Perché:** un record con una chiave come `a/b`, vuota o `..` veniva creato, ma `/{id}` non lo poteva raggiungere.

**Cosa:** `POST` rifiuta con 422 (`ERROR_KEY_NOT_ALLOWED`) una chiave stringa vuota, `.`, `..` o che contiene `/`.

**Dove:** `src/AppEngine.EFCore`.

**Verifica:** test di integrazione, visti fallire prima della correzione.

**Note:** un client che creava queste chiavi ora riceve 422; i record già salvati restano non raggiungibili dal CRUD.

---

### Duplicati del CRUD generico

**Perché:** una chiave o un valore unico già presente faceva rispondere 500.

**Cosa:** `POST` e `PUT` rispondono `409` con `ERROR_<ENTITÀ>_ALREADY_EXISTS`, senza dettagli del database; i duplicati in `DELETE` restano errori, come quelli di altre entità salvate con un comando separato; il duplicato si riconosce su PostgreSQL, SQL Server e SQLite, senza pacchetti nuovi.

**Dove:** `src/AppEngine.EFCore`.

**Verifica:** test di integrazione su SQLite e con gli errori di PostgreSQL e SQL Server simulati, visti fallire prima della correzione; nessuna prova su un server PostgreSQL o SQL Server vero.
**Note:** quando EF raggruppa i comandi in un batch (PostgreSQL, SQL Server), il duplicato di un’altra entità salvata insieme, per esempio una riga di audit, riceve comunque il `409` dell’entità.

---

### Sei difetti corretti senza rotture

**Perché:** `ForEach` perdeva le modifiche sulle sequenze differite, `GetFlags` falliva con un enum `ulong` che usa il bit alto, `MapEndpoints` falliva con un'implementazione esplicita, lo schema dei numeri scritti come stringa perdeva il `null`, una politica di sunset senza data pubblicava `01/01/0001` e un link di esempio, e `SaveChanges` in multi-tenancy rallentava in modo quadratico con molti dati owned.

**Cosa:**

- `ForEach` ed `ForEachAsync` materializzano le sequenze che non sono già collezioni e restituiscono quegli elementi;
- data e link di sunset si pubblicano solo se impostati e `ApiPoliciesSettings.Link` è vuoto di default;
- l'interceptor indicizza i proprietari per relazione e chiave.

**Dove:** `src/AppEngine`, `src/AppEngine.OpenApi`, `src/AppEngine.EFCore`, `docs/metapacchetto.md`.

**Verifica:** test per ogni difetto, visti fallire prima della correzione; per il rallentamento, salvataggio di 8.000 entità con dati owned passato da circa 12 s a circa 1 s.

**Note:** `ForEach` ed `ForEachAsync` leggono una sequenza differita un elemento alla volta, quindi la cancellazione la interrompe; gli elementi letti restano in memoria perché vengono restituiti.

---

### Icone e banner aggiornati

**Perché:** due coppie di icone avevano lo stesso disegno, il banner principale mostrava 15 pacchetti su 19 e il testo di due banner era superato.

**Cosa:** nuovo disegno per `Permissions` (interruttori) e `Caching.Redis` (nodo collegato a quattro istanze), con i rispettivi banner; banner principale con tutte le icone; testi dei banner di `Tools` ed `EFCore`.

**Dove:** `docs/images/`, `src/AppEngine.Permissions/icon.png`, `src/AppEngine.Caching.Redis/icon.png`.

**Verifica:** controllo visivo delle immagini e build in configurazione Release.

---

### README principale diviso in più file

**Perché:** il README principale era troppo lungo da leggere.

**Cosa:** nel README restano introduzione, pacchetti, avvio rapido, indice della documentazione, sicurezza e una sintesi delle dipendenze; installazione, metapacchetto, sviluppo ed elenco completo delle dipendenze sono in file propri.

**Dove:** `README.md`, `docs/installazione.md`, `docs/metapacchetto.md`, `docs/sviluppo.md`, `docs/dipendenze.md`, `src/*/README.md`, `CONTRIBUTING.md`.

**Verifica:** collegamenti ai file controllati; nessuna riga di contenuto persa nello spostamento.

---

### Documentazione riorganizzata e dipendenze dichiarate

**Perché:** i README dei pacchetti avevano sezioni e nomi diversi, il README principale non aveva un indice e le dipendenze NuGet non erano dichiarate in un solo punto.

**Cosa:**

- stesso schema di sezioni in tutti i README dei pacchetti, senza cambiare il testo;
- README principale con indice, pacchetti per area, collegamenti alla documentazione e sezione Dipendenze con autore e licenza;
- tolto dal README principale l’esempio di Serilog, già presente nel README del pacchetto.

**Dove:** `README.md`, `src/*/README.md`, `CONTRIBUTING.md`.

**Verifica:** nomi delle dipendenze uguali a quelli di `Directory.Packages.props`; licenze lette dai file `.nuspec`; nessuna riga di testo persa nel riordino.

---

### Test sull'ultima pagina piena del repository

**Perché:** il caso di un'ultima pagina piena, senza pagina successiva, non era più coperto dopo il passaggio al pacchetto `Repositories`.

**Cosa:** un caso in più in `GetPagedAsync_ReturnsThePageAndItsMetadata`.

**Dove:** `tests/AppEngine.EFCore.Repositories.Tests/RepositoryTests.cs`.

**Verifica:** test del progetto `AppEngine.EFCore.Repositories.Tests` in configurazione Release.

---

## 2026-12-28

### Permissions: correzioni dalla revisione del codice

**Perché:** con alcune configurazioni una negazione poteva non essere salvata o un permesso restare valido; sui metodi degli hub SignalR l'attributo non veniva applicato.

**Cosa:**

- le righe da modificare sono tracciate anche con `NoTracking`;
- la cache ignora il rinnovo anticipato;
- eliminando un permesso si scartano tutte le voci che lo contengono;
- il nome del claim del tenant è confrontato senza distinguere le maiuscole;
- `RequirePermission` vale anche sui metodi degli hub.

**Verifica:** un test per ogni caso.

---

### Permissions: documentazione e pubblicazione

**Perché:** il pacchetto è completo e va pubblicato come gli altri.

**Cosa:** workflow `publish_permissions.yml`; README del pacchetto con funzionalità e installazione; README principale aggiornato.

**Verifica:** build Release, test e creazione del pacchetto.

---

### Permissions: tenant e cache

**Perché:** un claim del tenant rinominato da ASP.NET Core non veniva trovato; con un database che non distingue le maiuscole l'eliminazione di un permesso poteva lasciare voci in cache.

**Cosa:** il tenant si legge anche dal nome rinominato; all'eliminazione si tolgono dalla cache tutte le grafie dei nomi.

**Verifica:** test che falliscono senza la correzione.

---

### Permissions: endpoint di amministrazione

**Perché:** gestire permessi e assegnazioni via API senza riscrivere gli endpoint in ogni applicazione.

**Cosa:**

- `MapPermissionAdminEndpoints` attiva endpoint protetti da un permesso scelto dall'applicazione;
- chi ha un tenant gestisce solo le assegnazioni del proprio;
- il permesso che li protegge non si elimina da lì. Gli elenchi del servizio accettano un filtro per tenant. Il pacchetto ora dipende da `TinyAppEngine.Results`.

**Verifica:** test HTTP di accesso negato, isolamento tra tenant, revoca immediata e input malevoli.

---

### Permissions: servizio di amministrazione

**Perché:** creare permessi e assegnarli senza scrivere sul database, con la revoca efficace subito.

**Cosa:** `IPermissionAdminService` crea, elenca, aggiorna ed elimina i permessi e gestisce le assegnazioni a ruoli e utenti; salva con una propria istanza del `DbContext` e invalida la cache per tag, così anche una lettura in corso non riporta un permesso revocato. Il pacchetto ora dipende da `OperationResultTools`.

**Verifica:** test di revoca immediata, lettura concorrente, database che ignora le maiuscole e input malevoli.

---

### Permissions: protezione degli endpoint

**Perché:** richiedere un permesso sugli endpoint senza scrivere una policy per ogni codice.

**Cosa:** `.RequirePermission("...")` per le Minimal API e l'attributo `[RequirePermission("...")]` per i controller MVC; `AddEnginePermissions` registra l'autorizzazione. Il pacchetto ora richiede il framework ASP.NET Core.

**Verifica:** test HTTP con `401`, `403` e `200` su endpoint, gruppi e controller.

---

### Permissions: calcolo dei permessi con cache

**Perché:** sapere cosa può fare un utente unendo i permessi dei suoi ruoli, le assegnazioni personali e il tenant.

**Cosa:**

- `AddEnginePermissions<TDbContext>` registra `IPermissionService`; negato per default, la negazione all'utente prevale, claim ambigui o malformati negano tutto, confronto esatto delle maiuscole.
- Le assegnazioni stanno nella cache `Permissions` di `TinyAppEngine.Caching`, da cui il pacchetto ora dipende.
- Il tenant è leggibile con un'implementazione propria di `IPermissionTenantReader`.

**Verifica:** test su SQLite in memoria per precedenze, isolamento tra tenant, claim ambigui, input ostili e cache.

---

### Fuso orario solo IANA, orologio dei token e opzioni validate all'avvio

**Perché:** un identificativo di Windows non è portabile, l'ora dei token non era sostituibile nei test e alcune opzioni non si controllavano all'avvio.

**Cosa:** `TimeZoneService` rifiuta gli identificativi non IANA; `JwtBearerService` usa il `TimeProvider` registrato per creare i token; `ApiDocs` e `ConfigureAndGet<T>` usano `ValidateOnStart`. **Rottura:** `Localization` passa alla 3.0.

**Verifica:** un test per ciascun comportamento, visto fallire prima della correzione.

---

### Auth.Identity: opzioni da appsettings.json e minimi di sicurezza

**Perché:** cambiare le regole di password e blocco senza ricompilare, senza poterle indebolire per errore.

**Cosa:** `AddTokenIdentity<TUser>(configuration, "Identity")` legge le `IdentityOptions` dalla configurazione, che vince sul codice; l'avvio fallisce con password sotto 12 caratteri, più di 5 tentativi, blocco sotto 5 minuti o disattivato per i nuovi utenti, e anche con meno di 220.000 iterazioni dell'hash o con il formato `IdentityV2`.

**Verifica:** test su precedenza, valori predefiniti, valori deboli o non leggibili.

---

### Nuovo pacchetto TinyAppEngine.Permissions: modello dei dati

**Perché:** gestire i permessi su tabelle dedicate, per ruolo e per utente, senza scriverli come claim nel token.

**Cosa:** pacchetto facoltativo (fuori dal metapacchetto) con le entità `PermissionDefinition`, `RoleAssignment` e `UserAssignment` e l'estensione `modelBuilder.AddPermissions()`; i test di architettura ammettono EF Core anche qui.

**Verifica:** test su SQLite in memoria per nomi delle tabelle, unicità, chiavi esterne e cancellazione a cascata.

**Note:** in sviluppo: calcolo dei permessi, protezione degli endpoint e amministrazione arrivano con i passi successivi.

---

### README, banner e icone dei package

**Perché:** tre package nuovi erano senza banner, alcune icone erano duplicate e diversi README non descrivevano tutto ciò che serve per usare il package.

**Cosa:** banner e icona propri per `Security`, `Auth.Identity` e `Auth.Keycloak`; README integrati per `Auth` (creazione, validazione e rinnovo dei token, lettura dei claim), `OpenApi` (impostazioni, parametri comuni, sunset), `Tools` (configurazione Keycloak), `Serialization`, `Localization`, `EFCore`, `EFCore.Repositories`, `EFCore.UnitOfWork`, `Auth.Identity` e per la pagina principale.

**Verifica:** le 18 icone sono tutte diverse; ogni README ha un banner esistente; i nuovi esempi compilano.

---

### Correzioni dalle revisioni di multi-tenancy e nuovi pacchetti

**Perché:** le revisioni hanno trovato casi non coperti nei pacchetti non ancora rilasciati.

**Cosa:**

- il controllo del tenant vale anche per i dati owned in tabelle separate;
- i controlli di Keycloak non dipendono più dagli eventi JWT;
- il login di Identity calcola un solo hash per tentativo;
- il rate limiting mantiene il limite globale già impostato;
- gli header accettano solo ASCII stampabile.

**Dove:** `src/AppEngine.EFCore`, `src/AppEngine.Auth.Keycloak`, `src/AppEngine.Auth.Identity`, `src/AppEngine.Security`.

**Verifica:** un test per ogni caso, visto fallire prima della correzione.

---

### Adattatore Identity

**Perché:** il login con ASP.NET Core Identity e il rilascio del JWT andavano scritti in ogni applicazione.

**Cosa:** nuovo pacchetto facoltativo `TinyAppEngine.Auth.Identity` con `AddTokenIdentity<TUser>()` e `IIdentityTokenService`; password di almeno 12 caratteri, blocco dopo 5 errori, 220.000 iterazioni.

**Dove:** `src/AppEngine.Auth.Identity`, `publish_auth_identity.yml`.

**Verifica:** test di login, blocco, secondo fattore e input anomali, con un archivio utenti in memoria; non provato con EF Core.

---

### Adattatore Keycloak

**Perché:** proteggere un’API con Keycloak richiedeva di configurare a mano la verifica dei token e la lettura dei ruoli.

**Cosa:** nuovo pacchetto facoltativo `TinyAppEngine.Auth.Keycloak` con `AddKeycloakAuthentication()`; rifiuta ID token, refresh token e firme simmetriche.

**Dove:** `src/AppEngine.Auth.Keycloak`, `publish_auth_keycloak.yml`.

**Verifica:** test con un realm simulato (token falsi, scaduti, di altri client, claim malformati); non provato con un Keycloak vero.

---

### Integration test e test di architettura

**Perché:** nessun test provava i pacchetti insieme, né impediva dipendenze non volute tra loro.

**Cosa / Dove:** `tests/AppEngine.IntegrationTests` (applicazione composta con il solo metapacchetto: token, tenant, validazione, errori, header, limiti, OpenAPI) e `tests/AppEngine.ArchitectureTests` (riferimenti ammessi tra i progetti, senza librerie aggiuntive).

**Verifica:** i nuovi test passano; una dipendenza vietata aggiunta di prova li fa fallire.

---

### Header di sicurezza e rate limiting

**Perché:** ogni applicazione doveva configurare da sé header di protezione e limiti alle richieste.

**Cosa:** nuovo pacchetto `TinyAppEngine.Security` (nel metapacchetto) con `UseSecurityHeaders()` e `AddDefaultRateLimiting()`; `429` con `Retry-After`. Nessun effetto finché non li si richiama.

**Dove:** `src/AppEngine.Security`, `publish_security.yml`.

**Verifica:** test su header, limiti, indirizzi IPv6 e `X-Forwarded-For` falsificato.

---

### Multi-tenancy

**Perché:** il filtro per tenant andava richiamato a ogni query e il tenant assegnato a mano: una dimenticanza esponeva i dati di un altro tenant.

**Cosa:** `AddMultiTenancy<TTenantId>()`, tenant letto da un claim, filtro globale `ApplyTenantQueryFilter` e interceptor che assegna il tenant e rifiuta le scritture non ammesse (`403` nel CRUD). Facoltativa.

**Dove:** `src/AppEngine.EFCore`.

**Verifica:** test di isolamento in lettura e scrittura e via HTTP; build Release senza avvisi e tutti i test.

---

### Controlli sulle pull request

**Perché:** sulle pull request partiva solo il linter: build e test giravano dopo il merge, durante la pubblicazione.

**Cosa / Dove:** nuovo `.github/workflows/ci.yml` con restore bloccato, verifica della formattazione, build, test, confronto dell’API pubblica (`.github/scripts/check-public-api.sh`, con la validazione dei pacchetti dell’SDK) e audit dei pacchetti; `CONTRIBUTING.md`. Una rottura dell’API ferma la PR, salvo che la major del pacchetto sia superiore a quella su `main`.

**Verifica:** gli stessi comandi in locale, compresa una rottura di prova bloccata dal controllo; il workflow non è ancora stato eseguito su GitHub.

---

### Concorrenza ottimistica

**Perché:** un conflitto di concorrenza produceva `500` e il `PUT` del CRUD sovrascriveva le modifiche altrui senza errori.

**Cosa:** se il modello ha un token di concorrenza il CRUD restituisce `ETag` e onora `If-Match` (`412`); i salvataggi sovrapposti rispondono `409`; nuovo `AddConcurrencyExceptionHandler()` per il codice fuori dal CRUD.

**Dove:** `src/AppEngine.EFCore`.

**Verifica:** test nuovi, visti fallire prima della correzione; build Release senza avvisi e tutti i test.

---

### Transazioni della unit of work

**Perché:** dopo un commit o un rollback fallito la transazione restava aperta e non se ne poteva avviare un’altra; con `EnableRetryOnFailure` le transazioni di `IUnitOfWork` non funzionavano.

**Cosa:** la transazione viene sempre rilasciata; nuovo `ExecuteInTransactionAsync`, che usa la strategia di riesecuzione del contesto: `EFCore.UnitOfWork` 4.0.

**Dove:** `src/AppEngine.EFCore.UnitOfWork`.

**Verifica:** test nuovi (il difetto di commit e rollback visto fallire prima della correzione); build Release senza avvisi e tutti i test.

---

### CRUD generico e registrazione dei servizi (EFCore)

**Perché:** senza `IHttpContextAccessor` il servizio dell’utente corrente non si risolveva, quello dell’applicazione veniva sostituito, `Location` era errato dentro un gruppo di route e il documento OpenAPI non descriveva le risposte.

**Cosa:**

- `AddInterceptors` registra l’accessor e non sostituisce un `ICurrentUserService` esistente;
- `Location` segue il percorso della richiesta;
- dichiarati `200`, `201`, `204` e `404`. In `Location` la chiave è codificata. Le entità senza una chiave singola del tipo `TKey`, comprese quelle a chiave composta, fermano l’avvio (prima rispondevano `500`);
- il controllo funziona anche con dipendenze solo `IAsyncDisposable`: `EFCore` 4.0 e metapacchetto 4.0.

**Dove:** `src/AppEngine.EFCore`.

**Verifica:** test nuovi, visti fallire prima della correzione; build Release senza avvisi e tutti i test.

---

### Versioni di Tools e del metapacchetto

**Perché:** dipendono da `Auth` e `OpenApi` 3.0 e senza nuova versione non avrebbero ricevuto le correzioni, o le avrebbero ricevute in una patch.

**Cosa:** **Rottura:** `TinyAppEngine.Tools` passa a 5.0 e `TinyAppEngine` a 4.0.

**Dove:** `src/AppEngine.Tools`, `src/AppEngine`, `docs/migrazione-v2.md`.

**Verifica:** build Release senza avvisi e tutti i test.

---

### Protezione di Swagger UI

**Perché:** la pagina restava aperta se le credenziali arrivavano solo a `MapDocumentationTool` o se `RequireAuthentication` era attivo solo nelle opzioni registrate, e si raggiungeva senza password con barre ripetute nel percorso.

**Cosa:**

- il middleware controlla le credenziali passate al metodo e, se mancano, quelle registrate;
- il controllo del percorso ignora i segmenti vuoti. **Rottura:** con `RequireAuthentication` e credenziali vuote l’applicazione non si avvia;
- `TinyAppEngine.OpenApi` passa a 3.0.

**Dove:** `src/AppEngine.OpenApi`.

**Verifica:** test nuovi, visti fallire prima della correzione; build Release senza avvisi e tutti i test.

---

### Durata dei token obbligatoria

**Perché:** senza `ExpirationTime` i token emessi scadevano nel 9999.

**Cosa:** **Rottura:** `ExpirationTime` è obbligatorio e positivo; `TinyAppEngine.Auth` passa a 3.0.

**Dove:** `src/AppEngine.Auth`, `docs/migrazione-v2.md`.

**Verifica:** test nuovi, visti fallire prima della correzione; build Release senza avvisi e tutti i test.

**Note:** i token già emessi restano validi finché non cambia la chiave di firma.

---

### Sorgente unica per i pacchetti

**Perché:** senza mapping un pacchetto omonimo poteva arrivare da un altro feed configurato sul PC.

**Cosa:** `NuGet.config` con la sola sorgente `nuget.org` e `packageSourceMapping`; la pubblicazione sul feed non cambia.

**Dove:** `NuGet.config`, `AppEngine.slnx`.

**Verifica:** restore in modalità bloccata in una cartella pacchetti vuota.

---

### Action fissate al commit

**Perché:** tre action usavano un tag, che può essere spostato su codice diverso.

**Cosa:** fissate al commit SHA, con la versione in commento; Dependabot continua ad aggiornarle.

**Dove:** `.github/workflows/linter.yml`, `.github/workflows/clean_workflow_run.yml`.

**Verifica:** SHA letti dai repository originali; i workflow non sono ancora stati eseguiti.

---

### A capo nel nome utente dei log

**Perché:** `UserName` arriva dai claim della richiesta e, se conteneva un a capo, poteva aggiungere righe ai log testuali.

**Cosa:** CR e LF sostituiti con `\r` e `\n`, come già per lo `User-Agent`.

**Dove:** `src/AppEngine.Logging.Serilog`.

**Verifica:** test nuovo, visto fallire prima della correzione; build Release senza avvisi e tutti i test.

---

### Rilascio 4.0.0

**Aggiunto:** pacchetti opzionali `TinyAppEngine.Caching` (FusionCache in memoria, cache con nome, chiavi per tenant e utente, attivazione di `HybridCache`) e `TinyAppEngine.Caching.Redis` (livello distribuito e backplane), con i rispettivi workflow di pubblicazione; `AddClientTimeZone()` in `Localization`.

**Modificato:**

- **Rottura:** cartelle e namespace riordinati e classi pubbliche non pensate per essere estese ora `sealed`;
- gli spostamenti sono nella [guida di migrazione](docs/migrazione-v2.md). Versioni dei pacchetti: `TinyAppEngine` 3.0, `Auth` 2.0, `EFCore` 3.0, `EFCore.UnitOfWork` 3.0, `Localization` 2.0, `Logging.Serilog` 2.0, `OpenApi` 2.0, `Serialization` 2.0, `Tools` 4.0, `Validations` 2.0, `Caching` 1.0 e `Caching.Redis` 1.0;
- `EFCore.Repositories` resta 2.0, `Errors` e `Results` restano 1.0. Icone, banner e README completati.

**Corretto:** **Rottura:** rimossi `Chunk` e `DistinctBy` di `TinyAppEngine`, che rendevano ambigue le chiamate con LINQ; l'esempio di `HybridCache` ora compila; `dotnet format` non segnala più errori.

**Note:** `TinyAppEngine.Caching.Redis` non è ancora stato provato su un server Redis vero (#254).

---

### Guida di migrazione aggiornata

**Perché:** la tabella dei namespace era precedente al riordino delle cartelle (#260).

**Cosa:** namespace e versioni attuali; per chi usa la 2.x, gli spostamenti e le classi diventate `sealed`.

**Dove:** `docs/migrazione-v2.md`.

**Verifica:** namespace confrontati con il codice v1 (`32d26ff`) e con quello attuale.

---

### README dei pacchetti completati

**Perché:** l'esempio di `HybridCache` non compilava senza `using ZiggyCreatures.Caching.Fusion;` e alcuni README non avevano installazione dal feed, compatibilità, sicurezza o licenza.

**Cosa:** riga aggiunta e sezioni mancanti completate.

**Dove:** `README.md`, README di `Auth`, `Caching`, `Caching.Redis`, `Logging.Serilog`, `Localization`.

**Verifica:** esempi C# di tutti i README compilati contro i progetti del repository.

---

### Banner per ogni pacchetto

**Perché:** cinque README non avevano il banner, quello di `EFCore` scriveva male "Entità" e quello principale mostrava 10 pacchetti su 15.

**Cosa:** banner nuovi per `Caching`, `Caching.Redis`, `EFCore.Repositories`, `EFCore.UnitOfWork` e `Logging.Serilog`; corretto quello di `EFCore`; quello principale con tutte le icone; badge nei README che non li avevano.

**Dove:** `docs/images/`, README dei cinque pacchetti.

**Verifica:** controllo visivo di ogni immagine.

**Note:** i README puntano a `main`: i banner nuovi si vedono dopo il merge di `develop` in `main`.

---

### Icone distinte per ogni pacchetto

**Perché:** `Logging.Serilog` aveva la stessa icona di `Tools`, `EFCore.Repositories` e `EFCore.UnitOfWork` la stessa di `EFCore`.

**Cosa:** tre icone nuove, nello stile delle altre.

**Dove:** `icon.png` di `AppEngine.Logging.Serilog`, `AppEngine.EFCore.Repositories` e `AppEngine.EFCore.UnitOfWork`.

**Verifica:** hash delle 15 icone tutti diversi; `dotnet pack` dei tre pacchetti con l'icona nuova.

---

### Workflow di pubblicazione di Caching.Redis

**Perché:** era l'unico pacchetto senza workflow e non si poteva pubblicare sul feed (#249).

**Cosa:** nuovo workflow, uguale a quello di `Caching`.

**Dove:** `.github/workflows/publish_caching_redis.yml`.

**Verifica:** restore in modalità bloccata, build Release, test e `dotnet pack` eseguiti in locale; il workflow parte solo su `main`.

**Note:** il pacchetto non è ancora stato provato su un server Redis vero (#254).

---

### Formattazione pulita

**Perché:** `dotnet format` segnalava errori e non si poteva usare come verifica (#255).

**Cosa:** una riga vuota dopo un blocco e le istruzioni delle lambda su righe separate; il comportamento non cambia.

**Dove:** `ProblemDetailsExtensions.cs`, `JwtBearerServiceTests.cs`, `SwaggerBasicAuthenticationMiddlewareTests.cs`.

**Verifica:** `dotnet format AppEngine.slnx --verify-no-changes --severity warn` senza segnalazioni, build Release e test superati.

---

### Rimossa la nota superata sullo User-Agent

**Perché:** il README di `Logging.Serilog` diceva ancora che CR/LF non erano rimossi (#242).

**Cosa:** nota eliminata.

**Dove:** `src/AppEngine.Logging.Serilog/README.md`.

**Verifica:** controllo del testo; il codice non cambia.

---

## 2026-12-27

### Sito di documentazione

**Perché:** le pagine di AppEngine nel wiki erano ferme alla versione 2 non pubblicata.

**Cosa:** nel repository `wiki` (`docs/appengine/`) una pagina per pacchetto, pagine generali aggiornate e pagina «Novità»; il codice non ancora rilasciato è segnalato.

**Dove:** repository `wiki`.

**Verifica:** `npm run typecheck` e `npm run build` del wiki superati.

---

### Cartelle, using globali ed expression body

**Perché:** le regole del backend chiedono una sola cartella `Interfaces/` e `Options/` per progetto, gli `using` in `GlobalUsings.cs` e l'expression body per i metodi a una sola espressione.

**Cosa:** metodi a una sola espressione riscritti con `=>`, `using` spostati in `GlobalUsings.cs`, cartelle riordinate. **Rottura** per chi usa i pacchetti, con questi cambi di namespace:

| Prima | Dopo |
|---|---|
| `AppEngine.Auth.JwtBearer.Interfaces` | `AppEngine.Auth.Interfaces` |
| `AppEngine.Auth.JwtBearer.Settings` | `AppEngine.Auth.Options` |
| `AppEngine.EFCore.Entities.Interfaces`, `AppEngine.EFCore.Services.Interfaces` | `AppEngine.EFCore.Interfaces` |
| `AppEngine.OpenApi.Settings` (classi di impostazioni) | `AppEngine.OpenApi.Options` |
| `AppEngine.Versioning.Options` (`ApiPoliciesSettings`) | `AppEngine.OpenApi.Options` |
| `AppEngine.Tools.Settings` | `AppEngine.Tools.Options` |
| `AppEngine.Validations.Validation` (solo `ValidationOptions`) | `AppEngine.Validations.Options` |
| `AppEngine.Routing` (solo `IEndpointRouteHandlerBuilder`) | `AppEngine.Interfaces` |

`OpenApiExposureResolver` resta in `AppEngine.OpenApi.Settings`.

**Dove:** `src/`, `tests/`, README, `CLAUDE.md`.

**Verifica:** build Release senza avvisi, `IDE0005` pulito e test superati.

---

### Classi pubbliche sigillate

**Perché:** le classi pubbliche non pensate per essere estese devono essere `sealed`.

**Cosa:**

- **rottura** per chi eredita da una di queste classi: interceptor, service di utente corrente e fuso orario, `ClientTimeProvider`, `UnitOfWork`, transformer OpenAPI, middleware di Swagger, convertitori JSON, classi di impostazioni e opzioni, `JwtBearerValidationResult` ed enricher Serilog.
- Restano estensibili `Repository` e `JwtBearerService`.
- Nuova versione major per `Auth` 2.0, `EFCore` 3.0, `EFCore.UnitOfWork` 3.0, `Localization` 2.0, `Logging.Serilog` 2.0, `OpenApi` 2.0, `Serialization` 2.0, `Tools` 4.0 e `Validations` 2.0; il metapacchetto `TinyAppEngine` passa a 3.0 perché porta con sé queste versioni.

**Dove:** `src/`, `CLAUDE.md`.

**Verifica:** build Release senza avvisi e test superati; nessuna classe del repository ereditava da quelle sigillate.

---

### Registrazione del fuso orario del client

**Perché:** il pacchetto Localization non registrava `TimeZoneService` e `ClientTimeProvider`: ogni applicazione doveva farlo a mano.

**Cosa:** nuovo metodo `AddClientTimeZone()`, che mantiene le registrazioni già presenti; chi registra i servizi a mano non deve cambiare nulla. Aggiunto il test che risolve `IJwtBearerService` dal contenitore.

**Dove:** `src/AppEngine.Localization/`, `tests/AppEngine.Localization.Tests/`, `tests/AppEngine.Auth.Tests/`.

**Verifica:** build Release senza avvisi e test superati.

---

### Pacchetto Caching.Redis: livello distribuito e backplane

**Perché:** con più istanze la cache va condivisa e le invalidazioni devono propagarsi (issue #243).

**Cosa:** nuovo pacchetto opzionale `TinyAppEngine.Caching.Redis` con `WithEngineRedis`: L2 Redis, backplane, serializzazione con `System.Text.Json`, connessione dalla sezione `Redis` validata all'avvio, canale del backplane uguale al prefisso delle chiavi.

**Dove:** `src/AppEngine.Caching.Redis/`, `tests/AppEngine.Caching.Redis.Tests/`, `Directory.Packages.props`, `AppEngine.slnx`, `README.md`.

**Verifica:** 21 test con doppi in memoria, ripetuti 30 volte senza errori; senza il backplane i test di invalidazione falliscono.

**Note:** due test su un Redis vero, attivati dalle variabili `TestRedis__*` e saltati senza server (deroga in `CLAUDE.md`); non ancora eseguiti su un server vero.

---

### Pacchetto Caching: impostazioni del livello distribuito

**Perché:** i pacchetti che aggiungono L2 o backplane devono poter usare le relative opzioni, senza cambiare il comportamento di chi usa solo la memoria (issue #243).

**Cosa:** `AllowDistributedCacheSettings` e `AllowBackplaneSettings` sul builder fanno accettare le opzioni solo per quella cache; validate anche le durate distribuite.

**Dove:** `src/AppEngine.Caching/`, `tests/AppEngine.Caching.Tests/`.

**Verifica:** build Release senza avvisi e 78 test del pacchetto superati.

---

### Pacchetto Caching: HybridCache

**Perché:** il codice che usa l'astrazione di Microsoft deve poter lavorare sulla cache dell'engine (issue #243).

**Cosa:** attivazione con `AsHybridCache` di FusionCache, documentata e coperta da test; nessun codice né dipendenza in più.

**Dove:** `src/AppEngine.Caching/README.md`, `tests/AppEngine.Caching.Tests/`, `CLAUDE.md`.

**Verifica:** test di registrazione, condivisione delle voci e del prefisso, invalidazione per tag e cache con nome.

---

### Pacchetto Caching: documentazione e pubblicazione

**Perché:** il pacchetto deve essere usabile e pubblicabile come gli altri (issue #235).

**Cosa:** README con tutte le opzioni in memoria, esempi e limiti con più istanze; nuovo workflow di pubblicazione su BaGet, avviato dal merge su `main` che tocca il pacchetto o a mano.

**Dove:** `src/AppEngine.Caching/README.md`, `README.md`, `.github/workflows/publish_caching.yml`.

**Verifica:** `dotnet pack` eseguito: nel `.nupkg` ci sono README, documentazione XML e la sola dipendenza FusionCache 2.10.0; nessun pacchetto vulnerabile.

---

### Pacchetto Caching: chiavi per tenant e utente

**Perché:** un dato in cache non deve passare da un tenant o da un utente all'altro (issue #235).

**Cosa:** nuovo `CacheKeys` con `ForTenant`, `ForUser` e `ForTenantUser`, che rifiuta gli identificativi vuoti, troppo lunghi o con separatori e caratteri di controllo.

**Dove:** `src/AppEngine.Caching/`, `tests/AppEngine.Caching.Tests/`.

**Verifica:** build Release senza avvisi, test superati: isolamento, identificativi ostili, fail-safe, timeout della factory, eager refresh, tag e stampede.

---

### Pacchetto Caching: cache con nome

**Perché:** dati diversi possono richiedere durate e prefissi diversi (issue #235).

**Cosa:** `AddEngineCaching(nome, ...)` registra una cache con nome, configurata da `Caching:<nome>` o da codice, risolvibile con `IFusionCacheProvider` o come servizio keyed. Ha gli stessi controlli all'avvio della cache predefinita.

**Dove:** `src/AppEngine.Caching/`, `tests/AppEngine.Caching.Tests/`.

**Verifica:** build Release senza avvisi, test superati, compresi l'isolamento tra due cache, i nomi non validi e le configurazioni errate.

---

### Pacchetto Caching: opzioni e validazione

**Perché:** la cache deve essere configurabile e un errore di configurazione deve emergere all'avvio (issue #235).

**Cosa:**

- `AddEngineCaching` legge la sezione `Caching`, modificabile da codice, oppure si configura solo da codice;
- prefisso e durata predefinita sono obbligatori;
- valori non validi, chiavi sconosciute e opzioni di L2 e backplane sono rifiutati. La variante senza parametri è stata rimossa (il pacchetto non è ancora pubblicato).

**Dove:** `src/AppEngine.Caching/`, `tests/AppEngine.Caching.Tests/`.

**Verifica:** build Release senza avvisi, test superati, compresi il binding di ogni opzione in memoria e i casi con valori ostili.

---

### Pacchetto Caching: scheletro

**Perché:** l'engine non offriva una cache (issue #235).

**Cosa:** nuovo pacchetto opzionale `TinyAppEngine.Caching` con `AddEngineCaching`, che registra FusionCache 2.10.0 (MIT) in sola memoria e ne restituisce il builder. Icona dedicata: un chip di memoria con un orologio.

**Dove:** `src/AppEngine.Caching/`, `tests/AppEngine.Caching.Tests/`, `Directory.Packages.props`, `AppEngine.slnx`, `README.md`.

**Verifica:** build Release senza avvisi, test superati, nessun pacchetto vulnerabile.

---

### Regole della cache attivate

**Perché:** l'engine avrà un pacchetto per la cache, e le regole relative stavano in un modulo non caricato.

**Cosa:** `backend-infra.md` spostato tra i moduli attivi; in `CLAUDE.md` registrate l'attivazione e la scelta della cache (FusionCache, solo L1).

**Dove:** `.claude/rules/`, `CLAUDE.md`.

**Verifica:** build Release e test eseguiti, nessun file di codice modificato.

---

### Rimossi i doppioni di LINQ da TinyAppEngine

**Perché:** `Chunk` e `DistinctBy` dell'engine avevano la stessa firma dei metodi di LINQ: con `using AppEngine.Extensions;` le chiamate erano ambigue (`CS0121`).

**Cosa:** rimossi i due metodi da `CollectionExtensions`; `TinyAppEngine` passa a 3.0.

**Dove:** `src/AppEngine/`, `tests/AppEngine.Tests/Extensions/CollectionExtensionsTests.cs`, `docs/migrazione-v2.md`.

**Verifica:** test di regressione visto fallire con `CS0121` prima della correzione; build Release senza avvisi e test superati.

**Note:** **rottura** per chi li chiama in forma statica (`CollectionExtensions.Chunk(...)`) o compila senza `using System.Linq;`.

---

### Rilascio 3.0.0

**Aggiunto:**

- pacchetti `TinyAppEngine.Auth`, `Logging.Serilog`, `EFCore.Repositories` e `EFCore.UnitOfWork`;
- esposizione configurabile di OpenAPI;
- CRUD paginato, filtri `WhereActive` e `ForTenant`, filtro facoltativo per la cancellazione logica;
- `UserId` e `IsAuthenticated` in `ICurrentUserService`;
- `SECURITY.md`, `CONTRIBUTING.md` e [guida di migrazione](docs/migrazione-v2.md).

**Modificato:**

- `TinyAppEngine` 2.0 diventa un metapacchetto;
- `TinyAppEngine.Tools` 3.0 contiene solo gli schemi di sicurezza OpenAPI. **Rottura:** JWT, repository, unit of work ed enricher Serilog cambiano pacchetto;
- il repository non salva mai;
- `StringExtensions` esce da `AppEngine.Tools`;
- gli endpoint CRUD paginano l'elenco e usano un solo formato di validazione;
- diversi cambi di comportamento sono elencati nella [guida di migrazione](docs/migrazione-v2.md).

**Corretto:** il soft delete conserva i dati collegati e vale anche per `SaveChanges`; il versionamento applica la sua configurazione; date e stringhe non dipendono dalla cultura corrente.

**Sicurezza:**

- il middleware HTTP accetta solo l'algoritmo JWT configurato, con limiti su dimensione e claim del token e lunghezza minima delle chiavi HMAC;
- l'autenticazione di Swagger rifiuta gli header malformati e confronta a tempo costante;
- lo `User-Agent` nei log è sanificato.

---

### Guida di migrazione e chiusura del piano precedente

**Perché:** chi usa la v1 non aveva un elenco unico di cosa cambiare (issue #153), e non era scritto quali punti di `PLAN.md` sono confluiti nella v2 (issue #154).

**Cosa:** nuova guida `docs/migrazione-v2.md`, richiamata dal README; appendice nell'ADR 0001. `CLAUDE.md` controllato: nessuna modifica necessaria.

**Dove:** `docs/`, `README.md`.

**Verifica:** namespace confrontati con il codice v1 (`32d26ff`) e con quello attuale; build e test invariati, solo documentazione.

---

### StringExtensions solo in TinyAppEngine

**Perché:** `AppEngine.Tools` e `TinyAppEngine` avevano le stesse estensioni in due namespace: chi installava il metapacchetto e importava entrambi otteneva chiamate ambigue (`CS0121`).

**Cosa:** rimossa la classe `AppEngine.Tools.Extensions.StringExtensions`; resta `AppEngine.Extensions.StringExtensions`. `TinyAppEngine.Tools` passa a 3.0 e `TinyAppEngine` a 2.0.

**Dove:** `src/AppEngine.Tools/`, `tests/AppEngine.Tools.Tests/`, `src/AppEngine/version.json`.

**Verifica:** build Release senza avvisi e test superati; gli stessi casi sono coperti dai test di `AppEngine.Tests`.

**Note:** **rottura** per chi usa le estensioni tramite `TinyAppEngine.Tools`: aggiungere `TinyAppEngine` e usare `using AppEngine.Extensions;`.

---

### Soft delete: i dati collegati non vanno più persi

**Perché:** la cascata di EF Core scatta alla `Remove`, prima dell'interceptor: cancellando logicamente un padre, i tipi owned venivano azzerati, i figli obbligatori caricati cancellati fisicamente e le chiavi dei figli opzionali messe a `NULL`.

**Cosa:** `SoftDeleteInterceptor` annulla la cascata sui dati collegati; i figli `ISoftDelete` restano cancellati logicamente, anche con `CascadeDeleteTiming = OnSaveChanges`.

**Dove:** `src/AppEngine.EFCore/Interceptors/SoftDeleteInterceptor.cs`, `tests/AppEngine.EFCore.Tests/Interceptors/SoftDeleteCascadeTests.cs`, README del pacchetto.

**Verifica:** test di regressione visti fallire prima della correzione; test del pacchetto superati.

**Note:** un figlio non `ISoftDelete` rimosso o scollegato nello stesso salvataggio del padre resta com'era.

---

### Guida ai contributi e segnalazione delle vulnerabilità

**Perché:** mancavano le indicazioni per chi vuole contribuire o segnalare una vulnerabilità (issue #152).

**Cosa:** `SECURITY.md` (segnalazione riservata tramite GitHub, supportata solo l'ultima versione di ogni pacchetto) e `CONTRIBUTING.md` (branch da `develop`, Conventional Commits, build e test richiesti).

**Dove:** `SECURITY.md`, `CONTRIBUTING.md`, `README.md`.

**Verifica:** restore in modalità bloccata, build e test citati nella guida eseguiti.

**Note:** la segnalazione privata di GitHub va attivata nelle impostazioni del repository.

---

### Gli avvisi di compilazione sono errori

**Perché:** con la build a zero avvisi, ogni avviso nuovo va fermato subito (issue #150).

**Cosa:** `TreatWarningsAsErrors` attivo per sorgenti e test; `NU1901` e `NU1902` restano avvisi.

**Dove:** `Directory.Build.props`, `src/Directory.Build.props`.

**Verifica:** un avviso di prova ferma la build in `src` e in `tests`; senza, 0 avvisi e 471 test superati.

---

### Estensioni per enum, stringhe e collezioni

**Perché:** restavano guard mancanti, ricerche ripetute e due eccezioni di `GetDescriptions` (issue #149).

**Cosa:**
- Cambia il comportamento: `GetDescriptions` accetta gli enum basati su `byte`, `short`, `long` e simili (`OverflowException` solo se un valore non sta in `int`) e, per i valori duplicati, tiene la prima descrizione.
- Cambia il comportamento: gli argomenti `null` di `ForEach`, `ForEachAsync`, `SelectAsync`, `ToListAsync`, `Remove` e delle estensioni degli enum producono `ArgumentNullException`.
- `Remove` su `List<T>` usa `RemoveAll`: con elementi uguali ora rimuove quello che soddisfa il predicato, non il primo uguale.
- Prestazioni: `GetFlags` lavora su un array, i `ResourceManager` sono in cache, `FirstCharToUpper` alloca una sola stringa.

**Dove:** `src/AppEngine/Extensions/`, `src/AppEngine.Tools/Extensions/StringExtensions.cs`.

**Verifica:** build Release con 0 avvisi, 471 test superati.

---

### Nessun avviso di compilazione

**Perché:** i 33 avvisi nascondevano quelli nuovi e impedivano di trattarli come errori (issue #148).

**Cosa:**
- Cambia il comportamento: `ShortDateConverter` e `UtcDateTimeConverter` scrivono le date con la cultura invariante (prima, con culture come `th-TH` o `ar-SA`, l'anno seguiva il calendario locale).
- Cambia il comportamento: `FirstCharToUpper` di `AppEngine` e `AppEngine.Tools` usa la cultura invariante.
- Cambia il comportamento: `KeyCloakSettings.AddOpenApiKeyCloakSettings` lascia i valori predefiniti, invece di `null`, per le chiavi mancanti.
- Senza cambi di comportamento: cultura esplicita su numeri, enum e risorse; rimossi gli inizializzatori superflui; i gestori CRUD con parametri di tipo generico passano come `Delegate`, perché mandavano in errore l'analizzatore ASP.NET (`AD0001`).
- `AV0029` è soppresso con motivazione: la registrazione per versione dei documenti OpenAPI serve alle app che usano `MapOpenApi`.

**Dove:** `AppEngine`, `AppEngine.Serialization`, `AppEngine.Tools`, `AppEngine.EFCore`, `AppEngine.OpenApi`.

**Verifica:** build Release con 0 avvisi; 468 test superati; i test sulle tre modifiche di comportamento fallivano prima della correzione.

---

### Ispezione dei pacchetti NuGet

**Perché:** prima del rilascio va controllato che cosa finisce nei `.nupkg` (issue #146).

**Cosa:** nessuna modifica al codice. I tredici pacchetti hanno licenza MIT, README, icona, documentazione XML e le dipendenze attese.

**Verifica:** `dotnet list package --vulnerable --include-transitive` senza vulnerabilità note; `--outdated` segnala solo versioni major più nuove (legate a .NET 11 e `OperationResultTools` 2.x), e con `--highest-minor` non resta nulla da aggiornare.

---

### Workflow di pubblicazione per tutti i pacchetti

**Perché:** cinque pacchetti non avevano un workflow di pubblicazione (issue #145) e il metapacchetto dipende da pacchetti che devono stare sul feed; le action erano referenziate per tag, che può essere spostato.

**Cosa:**

- nuovi `publish_auth`, `publish_openapi`, `publish_logging_serilog`, `publish_efcore_repositories` e `publish_efcore_unitofwork`.
- In tutti i tredici workflow di pubblicazione le action sono fissate al commit SHA, con la versione in commento.
- La pubblicazione sul feed resta a cura dell'autore.

**Dove:** `.github/workflows/`.

**Verifica:** ogni workflow nuovo punta a un progetto esistente e ripristino, build, test e `dotnet pack` sono stati eseguiti in locale; i workflow non sono ancora stati eseguiti su GitHub.

**Note:** al primo rilascio su `main` partono insieme più workflow: se `TinyAppEngine` viene pubblicato prima delle sue dipendenze, l'installazione riesce solo quando anche quelle sono sul feed.

---

### TinyAppEngine diventa un metapacchetto

**Perché:** nella v2 chi installa `TinyAppEngine` deve ricevere i pacchetti dell'engine senza aggiungerli uno per uno (issue #144).

**Cosa:**

- `TinyAppEngine` dipende da `Auth`, `EFCore`, `Errors`, `Localization`, `OpenApi`, `Results`, `Serialization`, `Tools` e `Validations`; il codice del core resta nel pacchetto.
- Fuori gli opzionali `EFCore.Repositories`, `EFCore.UnitOfWork` e `Logging.Serilog`.
- La versione resta 1.0 fino al rilascio 2.0.0.

**Dove:** `src/AppEngine/AppEngine.csproj`, lock file, README, due righe dei test di routing.

**Verifica:** build Release e test superati; il `.nupkg` dichiara le nove dipendenze e un'app di prova che installa solo `TinyAppEngine` riceve le dieci assembly.

**Note:** nel codice in un namespace `AppEngine.*`, `Results` ora indica il namespace `AppEngine.Results`: per quello di ASP.NET Core serve il nome completo.

---

### Un solo filtro di validazione

**Perché:** `ValidatorFilter` era duplicato tra `EFCore` e `Validations`, e la copia del CRUD ignorava `ConfigureValidation`; il titolo degli errori era una frase fissa in inglese (issue #143).

**Cosa:**

- `TinyAppEngine.EFCore` dipende da `TinyAppEngine.Validations` e ne usa il filtro. Il titolo predefinito è la chiave `ERROR_VALIDATION`;
- il `400` del filtro è un ProblemDetails. Rotture: negli endpoint CRUD `errors` è di default un oggetto per campo e non più una lista (la lista si ottiene con `ErrorResponseFormat.List`);
- il titolo cambia.

**Dove:** `src/AppEngine.Validations`, `src/AppEngine.EFCore`, test e README dei due pacchetti.

**Verifica:** test superati, compresi JSON malformato o con tipi errati (`400`), corpo oltre il limite di Kestrel (`413`) e `ConfigureValidation` sugli endpoint CRUD.

---

### Rimozione dei residui di paginazione e dei wrapper asincroni

**Perché:** `PagedResult<T>` duplicava il tipo di `OperationResultTools` e alcuni metodi aggiungevano `async`/`await` senza motivo (issue #142).

**Cosa:** `PagedResult<T>` risulta già rimosso con l'adozione di `PaginatedList<T>`; i wrapper del repository sono eliminati con il nuovo pacchetto, quello di `UnitOfWork.SaveChangesAsync` qui. Nessun cambio di comportamento.

**Dove:** `src/AppEngine.EFCore.UnitOfWork/UnitOfWork.cs`.

**Verifica:** ricerca di `PagedResult` in `src` e `tests` senza risultati; test della soluzione superati.

---

### Unit of work in un pacchetto facoltativo

**Perché:** il core di EFCore non deve imporre la unit of work, e la registrazione ripetuta la duplicava (issue #141).

**Cosa:** nuovo `TinyAppEngine.EFCore.UnitOfWork`. Rotture: `IUnitOfWork` e `UnitOfWork<TDbContext>` passano da `AppEngine.EFCore.UoW` a `AppEngine.EFCore.UnitOfWork`; la registrazione è `AddUnitOfWork<TDbContext>()`, una sola volta, e un secondo `DbContext` produce un errore all'avvio.

**Dove:** `src/AppEngine.EFCore.UnitOfWork`, `tests/AppEngine.EFCore.UnitOfWork.Tests`, `src/AppEngine.EFCore`, `AppEngine.slnx`, README.

**Verifica:** test superati, compreso quello di più scritture in un solo `SaveChanges`.

---

### Repository in un pacchetto facoltativo che non salva mai

**Perché:** il repository salvava a ogni scrittura, rendendo inutile la unit of work, e le pagine non erano ordinate né limitate (issue #140 e #163).

**Cosa:**

- nuovo `TinyAppEngine.EFCore.Repositories`. Rotture: il repository esce da `TinyAppEngine.EFCore`;
- `AddAsync`, `AddRangeAsync`, `UpdateAsync`, `UpdateRangeAsync`, `DeleteAsync`, `DeleteRangeAsync` sono rimossi;
- `DeleteByIdAsync` diventa `RemoveByIdAsync`, che non salva;
- `AddPersistenceUoW` è sostituito da `AddPersistence` più `AddUnitOfWork`. `GetPagedAsync` è sempre ordinata, accetta `sortBy` solo da una `SortMap` registrata e rispetta il `pageSize` massimo. `ExistsAsync` usa `AnyAsync`.

**Dove:** `src/AppEngine.EFCore.Repositories`, `tests/AppEngine.EFCore.Repositories.Tests`, `src/AppEngine.EFCore` (registrazione e README), `AppEngine.slnx`, README.

**Verifica:** test dei repository e del core superati, con nomi di ordinamento ostili e valori fuori limite.

---

### Interceptor anche su SaveChanges, indipendenti dall'ordine

**Perché:** gli interceptor agivano solo su `SaveChangesAsync`: con `SaveChanges` la cancellazione logica diventava una cancellazione vera e l'auditing veniva saltato. Il risultato dipendeva inoltre dall'ordine di registrazione (issue #139).

**Cosa:**

- audit e soft delete valgono anche per `SaveChanges`; la cancellazione logica valorizza `Deleted*` e `Updated*` con lo stesso istante, in qualsiasi ordine.
- Le date vengono da `TimeProvider` (`AddInterceptors` registra quello di sistema se manca).
- Nuovo `ApplySoftDeleteQueryFilter()`, facoltativo.

**Dove:** `src/AppEngine.EFCore` (`Interceptors`, `Filtering/ModelBuilderExtensions.cs`, `DependencyInjection`, README); test in `tests/AppEngine.EFCore.Tests`.

**Verifica:** test di EFCore superati, con le due modalità di salvataggio e i due ordini degli interceptor; build Release senza nuovi avvisi.

---

### CRUD di EFCore sul DbContext, con elenco paginato

**Perché:** il core di EFCore deve funzionare senza repository né unit of work (issue #138), e l'elenco CRUD restituiva intere tabelle.

**Cosa:**

- `MapCrudEndpoints` usa il `DbContext` e riceve il suo tipo come ultimo parametro generico (rottura). `GET /` è paginato (`pageNumber`, `pageSize`), ordinato per chiave, e risponde con `PaginatedList<T>` invece di un array (rottura);
- `pageSize` predefinito 20 e massimo 100, configurabile con `AddPaging`;
- valori fuori limite ricevono 400. I record cancellati logicamente rispondono 404 in tutti gli endpoint. Nuovi: `WhereActive`, `ForTenant` con `ITenantEntity<TTenantId>`, `PagingOptions`.

**Dove:** `src/AppEngine.EFCore` (`Endpoints`, `Filtering`, `Options`, `Entities/Interfaces`, `DependencyInjection`, README); test in `tests/AppEngine.EFCore.Tests`.

**Verifica:** test di EFCore superati, compresi i casi ostili di paginazione, tenant e record cancellati; build Release senza nuovi avvisi.

---

### Caratteri a capo nello User-Agent nei log

**Perché:** lo user agent entrava nel log così com'era: un header con CR e LF poteva far comparire righe false nei sink testuali (log forging, issue #137).

**Cosa:** `HttpContextEnricher` sostituisce CR e LF dello User-Agent con le sequenze visibili `\r` e `\n`. Il valore resta leggibile, ma non può più aprire una riga nuova.

**Dove:** `src/AppEngine.Logging.Serilog/HttpContextLogEventEnricher.cs`, `tests/AppEngine.Logging.Serilog.Tests/HttpContextEnricherTests.cs` (il test che documentava il comportamento precedente è sostituito dal test di regressione), `src/AppEngine.Logging.Serilog/README.md`.

**Verifica:** il test di regressione fallisce prima della correzione (valore con a capo reale) e passa dopo. `AppEngine.Logging.Serilog.Tests` 5 superati su 5; soluzione: build Release con 0 errori e 33 avvisi, 425 test superati e 0 falliti.

---

## 2026-12-26

### Algoritmo JWT accettato anche sulle richieste HTTP

**Perché:** il servizio `JwtBearerService` accettava solo l'algoritmo configurato, ma il middleware HTTP no: con una chiave HMAC, un token firmato con un altro algoritmo HMAC (HS384, HS512) era accettato sulle richieste protette. Non è sfruttabile con una chiave segreta condivisa, ma è una difesa mancante.

**Cosa:** il middleware imposta `ValidAlgorithms` con l'algoritmo configurato in `JwtBearerSettings.Algorithm`. Un token con un altro algoritmo riceve 401.

**Dove:** `src/AppEngine.Auth/SimpleAuthenticationExtensions.cs`; test in `tests/AppEngine.Auth.Tests/JwtBearerHttpLimitsTests.cs` (il test fallisce senza la correzione, con 200 al posto di 401); `src/AppEngine.Auth/README.md`.

**Verifica:** build Release senza errori; test di tutta la soluzione verdi.

---

### Compatibilità, avvisi di sicurezza ed esempi verificati

**Perché:** il README di ogni pacchetto non diceva su quale framework e con quali dipendenze funziona, gli avvisi di sicurezza erano sparsi e non coerenti, e gli esempi non erano mai stati compilati (issue #151).

**Cosa:**

- ogni pacchetto ha le sezioni `Compatibilità` (framework, dipendenze fissate, pacchetti AppEngine richiesti) e `Sicurezza` (rischi specifici del pacchetto). Gli esempi sono compilati e, dove possibile, avviati. Correzioni: l'esempio di `Auth` era incompleto e il JSON di configurazione non era valido;
- l'esempio di Swagger UI usava una firma sbagliata e non mostrava la protezione con credenziali;
- `Localization` dichiarava «rifiutati» i fusi orari non validi, mentre il tempo resta in UTC senza errore.

**Dove:** `README.md` e `src/*/README.md`.

**Verifica:**

- ogni esempio compilato in un progetto di prova fuori dal repository, con riferimento ai progetti locali, senza warning propri. Avvio con la configurazione del README: con chiave mancante o troppo corta l'avvio si blocca. Richieste HTTP: Swagger UI 200 aperta e 401 con la protezione attiva;
- `/status` di `Tools` 204;
- `/missing` 404 e `/duplicate` 409 in `Results`;
- `/boom` 500 senza messaggio in `Errors`;
- corpo non valido 422 in `Validations`;
- `+01:00` e `Mars/Olympus` danno UTC. Versioni di `OperationResultTools` lette dal feed NuGet: la 2.0.5 è `net11.0`, la 1.0.39 è `net8.0`, `net9.0` e `net10.0`. L'esempio di EF Core è compilato ma non avviato.

**Note:** i warning del build sono nei sorgenti delle librerie (baseline noto), non negli esempi.

---

### Icone e banner distinti per pacchetto

**Perché:** `OpenApi` e `Tools` avevano la stessa icona, `Auth` ne usava una quasi uguale, `Results` e `Validations` usavano simboli poco pertinenti. Mancavano i banner di `Auth` e `OpenApi`, e il banner della radice mostrava otto pacchetti su dieci.

**Cosa:**

- icone nuove per `Auth` (lucchetto), `OpenApi` (documento), `Results` (bandiera) e `Validations` (lista di controllo). Banner nuovi per `Auth` e `OpenApi`;
- banner di `Tools`, `Results` e `Validations` aggiornati;
- banner della radice con dieci pacchetti. Tutti i banner usano lo stesso schema grafico.

**Dove:** `src/*/icon.png`, `docs/images/banner*.png`, `README.md`, `src/AppEngine.Auth/README.md`, `src/AppEngine.OpenApi/README.md`, `src/AppEngine.Tools/README.md`.

**Verifica:** nessun doppione tra le dieci icone (hash); `dotnet pack` di `TinyAppEngine.Auth` include `icon.png` e `README.md`.

**Note:** la sezione JWT del README di `Tools` rimanda a `TinyAppEngine.Auth`; il README della radice elenca `TinyAppEngine.OpenApi` e ha l'albero della struttura completo. L'issue #147 (icona unica per la famiglia) è chiusa: l'icona è una per pacchetto.

---

### Lunghezza minima della chiave HMAC

**Perché:** la chiave di firma HS256 non aveva una lunghezza minima, quindi una chiave come `a` avviava l'applicazione. Una chiave corta si può indovinare offline da un token già ottenuto. La regola del progetto chiede almeno 256 bit per HS256 (issue #133).

**Cosa:**

- `JwtBearerSettingsValidator` rifiuta una `SecurityKey` più corta del minimo dell'algoritmo: 32 byte per `HS256`, 48 per `HS384`, 64 per `HS512` (la lunghezza dell'hash, RFC 7518).
- Il controllo avviene alla registrazione e all'avvio.
- Il messaggio non riporta il valore della chiave.

**Dove:** `src/AppEngine.Auth/JwtBearer/Settings/JwtBearerSettingsValidator.cs`, README di `AppEngine.Auth`.

**Verifica:** `tests/AppEngine.Auth.Tests/JwtBearerSettingsValidatorTests.cs`: matrice lunghezza e algoritmo ai limiti, messaggio senza chiave, avvio rifiutato con chiave di un byte.

---

### Limiti dei token anche sulle richieste HTTP

**Perché:** i limiti di dimensione e di numero di claim valevano solo per le chiamate dirette a `IJwtBearerService`. Le richieste HTTP autenticate passano dal middleware JWT e non li applicavano.

**Cosa:** il middleware controlla gli stessi limiti (`MaxTokenSizeBytes`, `MaxClaims`) in `OnMessageReceived`, prima della verifica della firma: un token che li supera riceve `401`. Un token non leggibile passa a validazione, che lo rifiuta come prima.

**Dove:** `src/AppEngine.Auth/SimpleAuthenticationExtensions.cs`.

**Verifica:** `tests/AppEngine.Auth.Tests/JwtBearerHttpLimitsTests.cs`: un token piccolo valido riceve `200`; un token oltre 8192 byte e uno con 70 claim ricevono `401`. I due test di rifiuto falliscono senza la correzione.

---

### Utente corrente basato sui claim

**Perché:** `ICurrentUserService` esponeva solo il nome utente, quindi chi serve l'identificativo o lo stato di autenticazione doveva leggere `HttpContext` a mano (issue #134).

**Cosa:** `ICurrentUserService` (`AppEngine.EFCore`) aggiunge `UserId`, letto dal claim `sub` o, se manca, da `ClaimTypes.NameIdentifier`, e `IsAuthenticated`. `UserName` non cambia. Chi implementa l'interfaccia a mano deve aggiungere i due membri.

**Dove:** `src/AppEngine.EFCore/Services/CurrentUserService.cs`, `src/AppEngine.EFCore/Services/Interfaces/ICurrentUserService.cs`.

**Verifica:** `tests/AppEngine.EFCore.Tests/Services/CurrentUserServiceTests.cs` copre utente anonimo, assenza di contesto HTTP, precedenza di `sub` su `NameIdentifier` e utente autenticato.

---

### Test del percorso Keycloak

**Perché:** il percorso Keycloak (`KeyCloakSettings`, schema OAuth2 nella documentazione) non aveva test, e il refactoring di `AppEngine.Auth` doveva lasciarlo invariato (issue #135).

**Cosa:** nessun cambio di comportamento e nessun adattatore nuovo: si aggiungono test sulle impostazioni, che leggono la sezione `Keycloak` e costruiscono gli endpoint OpenID Connect del realm.

**Dove:** `tests/AppEngine.Tools.Tests/Settings/KeyCloakSettingsTests.cs`.

**Verifica:** i test coprono lettura della sezione, URL di autorizzazione e di token, e argomenti nulli.

---

### Nuovo pacchetto AppEngine.Auth

**Perché:** l'autenticazione JWT Bearer stava in `AppEngine.Tools`, insieme agli schemi OpenAPI. Un progetto che usa solo il JWT non deve portarsi dietro OpenAPI, e viceversa (issue #133).

**Cosa:** nuovo pacchetto `TinyAppEngine.Auth` (`src/AppEngine.Auth`, namespace `AppEngine.Auth.*`) con `JwtBearerService`, `IJwtBearerService`, `JwtBearerSettings`, `ClaimExtensions` e `AddSimpleAuthentication`, spostati da `AppEngine.Tools.SimpleAuthentication`. Il codice non cambia comportamento: `ClockSkew` resta a 5 minuti e `iss` e `aud` restano verificati solo se configurati.

**Dove:** `src/AppEngine.Auth/` (nuovo, con csproj, README, icona e `version.json`), `src/AppEngine.Tools/AppEngine.Tools.csproj` (dipende da Auth e non più da `Microsoft.AspNetCore.Authentication.JwtBearer`), `src/AppEngine.Tools/OpenApi/SimpleAuthentication/AuthenticationDocumentTransformer.cs` (namespace di `JwtBearerSettings`), `tests/AppEngine.Auth.Tests/` (nuovo, con i 23 test JWT spostati da `AppEngine.Tools.Tests`), `AppEngine.slnx`, `README.md`, `src/AppEngine.Tools/README.md`.

**Verifica:** `dotnet build AppEngine.slnx -c Release --no-incremental`: 0 errori, 42 avvisi (baseline). Test: `AppEngine.Auth.Tests` 23 superati, `AppEngine.Tools.Tests` 2 superati, `AppEngine.OpenApi.Tests` 27 superati.

**Note:** rottura voluta: il namespace passa da `AppEngine.Tools.SimpleAuthentication` ad `AppEngine.Auth`, e chi usa il JWT deve aggiungere il pacchetto `TinyAppEngine.Auth`. Il pacchetto `TinyAppEngine.Tools` lo porta comunque come dipendenza, quindi l'installazione esistente continua a compilare dopo il cambio di `using`.

---

### Validazione e limiti dei token JWT

**Perché:** un token molto grande o con troppi claim consuma risorse durante la validazione, e le impostazioni JWT sbagliate venivano scoperte solo alla prima richiesta, o non venivano scoperte affatto (issue #133).

**Cosa:**

- `JwtBearerService` rifiuta i token oltre `MaxTokenSizeBytes` (default 8192 byte) e con più di `MaxClaims` claim (default 64), prima della verifica della firma.
- Le impostazioni JWT si validano con `JwtBearerSettingsValidator` alla registrazione e all'avvio dell'host (`ValidateOnStart`).
- La chiave di firma si costruisce una sola volta.
- I due controlli su `Issuers` e `Audiences` usano `Length > 0` al posto di `Any()`, senza cambiare comportamento.

**Dove:** `src/AppEngine.Auth/JwtBearer/JwtBearerService.cs`, `src/AppEngine.Auth/JwtBearer/Settings/JwtBearerSettings.cs`, `src/AppEngine.Auth/JwtBearer/Settings/JwtBearerSettingsValidator.cs` (nuovo), `src/AppEngine.Auth/SimpleAuthenticationExtensions.cs`, `tests/AppEngine.Auth.Tests/JwtBearerServiceTests.cs`, `tests/AppEngine.Auth.Tests/JwtBearerSettingsValidatorTests.cs` (nuovo), `src/AppEngine.Auth/README.md`.

**Verifica:** `dotnet build AppEngine.slnx -c Release --no-incremental`: 0 errori, 40 avvisi (erano 42: i 2 CA1860 di `Issuers`/`Audiences` sono corretti). Test: `AppEngine.Auth.Tests` 38 superati (15 nuovi: token oltre il limite di dimensione, oltre il limite di claim, con i default e con valori configurati; validazione di ogni campo; registrazione con e senza chiave); in totale 368 superati su 10 progetti.

**Note:** rottura: un progetto con impostazioni JWT incomplete non si avvia più, mentre prima falliva alla prima richiesta. I limiti sono in configurazione e i default sono quelli scelti per la v2.

---

### Esposizione OpenAPI configurabile

**Perché:** l'esposizione del documento OpenAPI si decideva a mano in ogni progetto con `IsDevelopment()`, senza un'opzione per nasconderla del tutto o per proteggerla in produzione (issue #131).

**Cosa:**

- nuova chiave `OpenApi:Exposure` con valori `None`, `Development` (predefinito) e `Authenticated`, letta da `OpenApiExposureResolver`.
- `MapOpenApiExposure()` mappa il documento di ogni versione e, con `Authenticated`, richiede la policy di autorizzazione predefinita.
- `MapDocumentationTool` non mostra più la UI quando il documento non è esposto.
- Un valore sconosciuto blocca l'avvio.

**Modificato:** con la configurazione predefinita, in produzione la UI (Scalar o Swagger UI) non è più mostrata. Chi la voleva lì imposta `Authenticated`.

**Dove:** `src/AppEngine.OpenApi/` (`Enums/OpenApiExposure.cs`, `Settings/OpenApiExposureResolver.cs`, `DependencyInjection/ServiceCollectionExtensions.cs`), README di `AppEngine.OpenApi` e `AppEngine.Tools`.

**Verifica:** `tests/AppEngine.OpenApi.Tests/Exposure/OpenApiExposureTests.cs`: risoluzione del valore (default, maiuscole, valori sconosciuti), matrice esposizione e ambiente, endpoint reali del documento e della UI Swagger. Suite OpenAPI: 64 test verdi.

---

### Warning CS0618 e orario dal TimeProvider nel documento OpenAPI

**Perché:** i transformer usavano API OpenAPI obsolete (`Example`, `AllowEmptyValue`) e `DateTime.Now`, che rendeva l'esempio di orario non deterministico (piano, Fase 6 punti 10 e 13; sub-issue #132).

**Cosa:**

- `TimeExampleSchemaTransformer` legge l'orario dal `TimeProvider` iniettato (registrato con `TryAddSingleton` se l'app non ne fornisce uno) e scrive `Examples` al posto di `Example`;
- `WriteNumberAsStringSchemaTransformer` copia `Examples`;
- `CamelCaseQueryParametersOperationTransformer` non copia più `AllowEmptyValue`.

**Dove:** `src/AppEngine.OpenApi/TimeExampleSchemaTransformer.cs`, `WriteNumberAsStringSchemaTransformer.cs`, `CamelCaseQueryParametersOperationTransformer.cs`, `DependencyInjection/ServiceCollectionExtensions.cs`, `tests/AppEngine.OpenApi.Tests/Transformers/TimeExampleSchemaTransformerTests.cs` (nuovo).

**Verifica:** build Release senza warning CS0618 nel progetto OpenApi; test con orologio fisso che verificano l'esempio `10:20:30` nella proprietà `examples` e documento identico a parità di orologio.

**Note:** **Modifica dell'output:** il documento OpenAPI esprime l'esempio degli orari con `examples` invece di `example`; `allowEmptyValue` non viene più generato sui parametri in camelCase (ASP.NET non lo imposta di default).

---

### Middleware Swagger: header malformati e confronto a tempo costante

**Perché:** con un header `Authorization` malformato (base64 non valido o header non parsabile) il middleware di Swagger lanciava un'eccezione e rispondeva 500; il confronto di user name e password non era a tempo costante (piano, Fase 6 punto 5; sub-issue #130).

**Cosa:**

- il middleware legge le credenziali senza eccezioni (`AuthenticationHeaderValue.TryParse`, `Convert.TryFromBase64String`) e confronta user name e password con `CryptographicOperations.FixedTimeEquals`, valutando entrambi i confronti.
- Lo schema `Basic` è riconosciuto senza distinguere maiuscole e minuscole, come da RFC 7235.
- Un header non valido risponde 401 con la challenge `WWW-Authenticate: Basic`.

**Dove:** `src/AppEngine.OpenApi/Middleware/SwaggerBasicAuthenticationMiddleware.cs`, `tests/AppEngine.OpenApi.Tests/Middleware/SwaggerBasicAuthenticationMiddlewareTests.cs`.

**Verifica:** test su header malformati (base64 non valido, parametro vuoto, un solo segmento, caratteri di controllo), credenziali vuote e non ASCII. Con il codice precedente cinque casi malformati falliscono; con la correzione tutti i test passano.

**Note:** `FixedTimeEquals` restituisce `false` subito se le lunghezze differiscono: la lunghezza di user name e password resta osservabile, come negli altri confronti dell'engine.

---

### Il versionamento applica la sua configurazione

**Perché:** `AddApiVersioning(options => options = apiVersionOptions)` riassegnava solo il parametro della lambda, quindi il reader per segmento di URL e le policy di versione non arrivavano mai ad Asp.Versioning (piano, Fase 6, punto 1; sub-issue #129).

**Cosa:** `AddVersioningApi` applica direttamente alle opzioni di `AddApiVersioning` il reader per segmento di URL e le policy di versione tramite `ApplyApiVersioningOptions`; rimosso `SetApiVersioningOptions`, che non era usato altrove.

**Dove:** `src/AppEngine.OpenApi/DependencyInjection/ServiceCollectionExtensions.cs`, `tests/AppEngine.OpenApi.Tests/Versioning/ApiVersioningConfigurationTests.cs` (nuovo).

**Verifica:** i test `ApiVersioningConfigurationTests` passano con la correzione e il test sul query string fallisce con il codice precedente.

**Note:**

- **Rottura:** le route cambiano per chi dipendeva dal bug.
- Con il reader per segmento di URL la versione va nel path (`/api/v1/...`) e non più nella query string.
- Le policy di versione emettono header solo con `ReportApiVersions` attivo, che non è impostato: la scelta è aperta.

---

### Nuovo pacchetto AppEngine.Logging.Serilog (opzionale)

**Perché:** l'arricchimento dei log con i dati HTTP era nel core, che quindi dipendeva da Serilog anche per chi non lo usa (piano, Fase H; sub-issue #136).

**Cosa:** nuovo pacchetto `TinyAppEngine.Logging.Serilog` (`src/AppEngine.Logging.Serilog`, namespace `AppEngine.Logging.Serilog`) con `HttpContextEnricher`, spostato dal core senza modifiche di comportamento. `TinyAppEngine` non dipende più da `Serilog.AspNetCore`.

**Dove:** `src/AppEngine.Logging.Serilog/` (nuovo, con csproj, README, icona e `version.json`), `src/AppEngine/AppEngine.csproj` (rimosso `Serilog.AspNetCore`), `tests/AppEngine.Logging.Serilog.Tests/` (nuovo; spostati i test dell'enricher da `AppEngine.Tests`), `AppEngine.slnx`, `README.md`.

**Verifica:** build Release senza nuovi warning (42, baseline); tutti i test verdi (5 test dell'enricher ora nel nuovo progetto); pacchetto `TinyAppEngine.Logging.Serilog` creato con DLL, README e icona.

**Note:**

- **Rottura:** chi usava `AppEngine.Logging.HttpContextEnricher` deve aggiungere `TinyAppEngine.Logging.Serilog` e cambiare il namespace in `AppEngine.Logging.Serilog`.
- Il nome della classe resta `HttpContextEnricher`.
- Lo user agent non è ancora sanificato da CR/LF: è la sub-issue #137.

---

### Rilascio 2.1.0

**Aggiunto:** pacchetto `TinyAppEngine.OpenApi` (`AppEngine.OpenApi`), con documentazione OpenAPI, versionamento, interfacce Scalar e Swagger; in `AppEngine.Tools` restano le autenticazioni `AddSimpleAuthentication` e `AddKeyCloakAuthentication` su `OpenApiOptions`. La sezione `ApiDocs` è ora associata a `ApiDocsSettings`.

**Modificato:**

- namespace OpenAPI spostati da `AppEngine.Tools` a `AppEngine.OpenApi`;
- valori predefiniti neutri in `ApiDocsSettings` (niente licenza MIT né link di default);
- `ValidateTokenAsync` e `RefreshTokenAsync` di `JwtBearerService` accettano un `CancellationToken`;
- rimosso `ConfigureAwait(false)` dal codice della libreria. **Rottura:** chi usa i namespace OpenAPI o i metodi JWT citati deve aggiornare il codice;
- `TinyAppEngine.Tools` dipende da `TinyAppEngine.OpenApi`, quindi non va pubblicato prima del workflow di #145.

**Corretto:** `ReplaceIgnoreCase` tratta il testo sostitutivo come letterale; il titolo configurato (`ApiDocs:TitleInfoApiVersion`) resta nel documento OpenAPI con il versionamento.

---

### Nuovo pacchetto AppEngine.OpenApi

**Perché:** la documentazione OpenAPI, il versionamento delle API e le interfacce Scalar e Swagger stavano in `AppEngine.Tools`, insieme all'autenticazione JWT. Separarli permette di usare la documentazione senza portarsi dietro l'autenticazione, come previsto dalla Fase F del piano (issue #128).

**Cosa:**

- nuovo pacchetto `TinyAppEngine.OpenApi` (`src/AppEngine.OpenApi`, namespace `AppEngine.OpenApi.*`) con i trasformatori OpenAPI, le impostazioni `ApiDocs`, `OpenApi`, `Scalar` e `Swagger`, il middleware di autenticazione di Swagger, `AddVersioningApi`, `MapDocumentationTool`, `MapToolSwaggerUI` e `MapToolScalar`.
- In `AppEngine.Tools` restano l'autenticazione JWT, `KeyCloakSettings`, i trasformatori di autenticazione OpenAPI e `ConfigureAndGet`.
- `AddVersioningApi` di Tools mantiene la firma precedente e passa al pacchetto OpenApi la descrizione dell'autenticazione.
- Il comportamento e l'ordine dei trasformatori non cambiano.

**Dove:** `src/AppEngine.OpenApi/` (nuovo, con csproj, README, icona e `version.json`), `src/AppEngine.Tools/AppEngine.Tools.csproj` (dipende da OpenApi), `src/AppEngine.Tools/DependencyInjection/ServiceCollectionExtensions.cs`, `src/AppEngine.Tools/Extensions/OpenApiAuthenticationExtensions.cs` (nuovo), `tests/AppEngine.OpenApi.Tests/` (nuovo; spostati i test di versionamento e del middleware Swagger), `AppEngine.slnx`.

**Verifica:**

- `dotnet build AppEngine.slnx -c Release --no-incremental`: 0 errori, 42 avvisi (baseline).
- `dotnet test AppEngine.slnx -c Release --no-build`: 0 falliti su 9 progetti; OpenApi 27, Tools 25, altri invariati (353 in totale come prima).
- `dotnet list package --vulnerable --include-transitive` su `AppEngine.OpenApi` e `AppEngine.Tools`: nessun pacchetto vulnerabile.

**Note:**

- rottura voluta dei namespace (`AppEngine.Tools.OpenApi`, `AppEngine.Tools.Settings` per le impostazioni OpenAPI, `AppEngine.Tools.Versioning`, `AppEngine.Tools.Middleware`, `AppEngine.Tools.Enums`), come da piano.
- `OpenApiHelpers` resta interno e visibile solo a Tools (`InternalsVisibleTo`).
- Il pacchetto `TinyAppEngine.OpenApi` non è ancora pubblicato: il workflow di pubblicazione è nella sub-issue #145 (K2); fino ad allora non si pubblica `TinyAppEngine.Tools`, che ora ne dipende.

---

### La sezione ApiDocs è associata a ApiDocsSettings

**Perché:** `ApiDocsSettings` non era associato a nessuna sezione di configurazione: i valori scritti nel file non avevano effetto e il documento OpenAPI usava sempre i predefiniti (issue #201).

**Cosa:** `AddVersioningApi` associa la sezione `ApiDocs` a `ApiDocsSettings` con `services.Configure<ApiDocsSettings>(configuration.GetSection("ApiDocs"))`, lo stesso schema usato per l'autenticazione semplice.

**Dove:** `src/AppEngine.Tools/DependencyInjection/ServiceCollectionExtensions.cs`, `tests/AppEngine.Tools.Tests/Versioning/ApiDocsSettingsBindingTests.cs` (nuovo).

**Verifica:** il test di associazione è fallito prima della correzione (`Expected "Orders API" Actual "API"`) e passa dopo. `dotnet build AppEngine.slnx -c Release --no-incremental`: 0 errori, 42 avvisi (baseline). `AppEngine.Tools.Tests`: 51 superati, 0 falliti.

**Note:** il titolo configurato non compariva nel documento con `AddVersioningApi`: è corretto nella voce successiva.

---

### Il titolo configurato resta nel documento OpenAPI con il versionamento

**Perché:** con `AddVersioningApi` il titolo del documento era `<nome applicazione> | v1`, perché il transformer del versionamento (`ApiExplorerTransformer`) gira dopo il nostro e sovrascrive `Info.Title`; il valore di `ApiDocs:TitleInfoApiVersion` non compariva (issue #201).

**Cosa:** il transformer `DocumentInfoDocumentTransformer` viene registrato con `PostConfigure<OpenApiOptions>` invece che nella configurazione del documento, così gira dopo quello del versionamento e l'ultimo titolo è quello configurato. Il resto delle informazioni (versione, descrizione, deprecazione, licenza, link esterno) è prodotto dal nostro transformer come prima.

**Dove:** `src/AppEngine.Tools/DependencyInjection/ServiceCollectionExtensions.cs`, `tests/AppEngine.Tools.Tests/Versioning/ApiDocsSettingsBindingTests.cs` (test `AddVersioningApi_ConfiguredTitle_IsPublishedInOpenApiDocument`).

**Verifica:**

- il test ha fallito prima della correzione (`Expected "Orders API" Actual "testhost | v1"`) e passa dopo.
- `dotnet build AppEngine.slnx -c Release --no-incremental`: 0 errori, 42 avvisi (baseline).
- `dotnet test AppEngine.slnx -c Release --no-build`: 0 falliti; `AppEngine.Tools.Tests` 52 superati.

**Note:** l'ordine dei transformer è quello osservato con questo pacchetto (`Asp.Versioning.OpenApi` 10.2.3); se si aggiorna il pacchetto, il test di titolo lo verifica.

---

### Valori predefiniti neutri in ApiDocsSettings

**Perché:** i valori predefiniti di `ApiDocsSettings` erano testi di esempio («MinimalApi.Template project», `https://www.yourwebsite.com/api-docs`, licenza MIT) che finivano nel documento OpenAPI di chi non configurava la sezione (issue #192). La licenza MIT, in particolare, descriveva la libreria e non l'API di chi la usa.

**Cosa:**

- il titolo predefinito è `API`;
- descrizione, testo del link esterno, link esterno e licenza sono vuoti e non vengono pubblicati finché non si configurano. Con la descrizione vuota il campo `info.description` è omesso. **Rottura (comportamento):** chi si aspettava la licenza MIT o il link di default deve configurarli;
- `ExternalDocsUri` e `LicenseUri` sono ora `Uri?`.

**Dove:** `src/AppEngine.Tools/Settings/ApiDocsSettings.cs`, `src/AppEngine.Tools/Versioning/Transformers/DocumentInfoDocumentTransformer.cs`, `tests/AppEngine.Tools.Tests/Versioning/DocumentInfoDocumentTransformerTests.cs` (nuovo), `tests/AppEngine.Tools.Tests/AppEngine.Tools.Tests.csproj` (`InterceptorsNamespaces`, come in `AppEngine.Tests`).

**Verifica:**

- il test sui valori predefiniti è fallito prima della correzione (`Actual: "Route Versioning Web API"`) e passa dopo.
- `dotnet build AppEngine.slnx -c Release --no-incremental`: 0 errori, 42 avvisi (baseline di #176, nessuno nuovo).
- `dotnet test AppEngine.slnx -c Release --no-build`: 0 falliti su 8 progetti (`AppEngine.Tools.Tests` 50).

**Note:**

- la sezione `ApiDocs` non è associata alla configurazione in nessun punto del codice: un valore nel file di configurazione non ha effetto.
- Il problema è in #201.
- Con la registrazione completa di `AddVersioningApi` il titolo del documento risulta `<nome applicazione> | v1` (comportamento del versionamento, da verificare in #201): il test usa un provider di versioni fisso per isolare il transformer.

---

### ReplaceIgnoreCase tratta il testo sostitutivo come letterale

**Perché:** `ReplaceIgnoreCase` escapava il pattern ma passava il sostitutivo a `Regex.Replace`, che interpretava `$&`, `$1` e simili: `"abc".ReplaceIgnoreCase("b", "$&$&")` dava `abbc` invece di `a$&$&c` (issue #193).

**Cosa:**

- la sostituzione usa `string.Replace` con `StringComparison.OrdinalIgnoreCase`, senza regex.
- Un pattern vuoto restituisce la stringa invariata (con `string.Replace` sarebbe un'eccezione; con la regex precedente inseriva il sostitutivo tra ogni carattere).
- Il test che fissava il comportamento errato è stato riscritto sull'esito atteso.

**Dove:** `src/AppEngine/Extensions/StringExtensions.cs`, `src/AppEngine.Tools/Extensions/StringExtensions.cs` (stessa correzione nelle due copie), `tests/AppEngine.Tests/Extensions/StringExtensionsTests.cs`, `tests/AppEngine.Tools.Tests/Extensions/StringExtensionsTests.cs` (nuovo).

**Verifica:**

- il test del sostitutivo letterale è fallito prima della correzione (`Actual: "abbc"`) e passa dopo.
- `dotnet build AppEngine.slnx -c Release --no-incremental`: 0 errori, 42 avvisi (baseline di #176, nessuno nei metodi toccati).
- `dotnet test AppEngine.slnx -c Release --no-build`: 0 falliti su 8 progetti (`AppEngine.Tests` 119, `AppEngine.Tools.Tests` 48).

**Note:** la copia in `AppEngine.Tools` non ha test precedenti; ne ha uno nuovo che copre il caso del bug.

---

### CancellationToken in JwtBearerService

**Perché:** `ValidateTokenAsync` e `RefreshTokenAsync` erano gli unici metodi pubblici asincroni senza `CancellationToken`, in contrasto con la regola di propagarlo (issue #127).

**Cosa:** aggiunto `CancellationToken cancellationToken = default` come ultimo parametro di `ValidateTokenAsync` e di `RefreshTokenAsync` (interfaccia e implementazione). La validazione controlla l'annullamento prima di iniziare. **Rottura:** chi ha compilato contro la versione precedente va ricompilato, perché la firma dei due metodi è cambiata; il codice sorgente che non passa il token resta compatibile.

**Dove:** `src/AppEngine.Tools/SimpleAuthentication/JwtBearer/Interfaces/IJwtBearerService.cs`, `src/AppEngine.Tools/SimpleAuthentication/JwtBearer/JwtBearerService.cs`, `tests/AppEngine.Tools.Tests/SimpleAuthentication/JwtBearerServiceTests.cs`.

**Verifica:** `dotnet build AppEngine.slnx -c Release --no-incremental`: 0 errori, 42 avvisi (stessa baseline di #176, nessuno nuovo nei file toccati); `dotnet test AppEngine.slnx -c Release --no-build`: 0 falliti su 8 progetti (47 in `AppEngine.Tools.Tests`, con i due test di annullamento).

**Note:** la validazione dei token è solo CPU, quindi il token ha effetto solo prima dell'avvio del lavoro.

---

### Rimozione di ConfigureAwait(false) dalle librerie

**Perché:** il progetto è ASP.NET Core, dove il contesto di sincronizzazione non esiste; l'uso in cinque punti era l'unico caso nel codice ed era incoerente con il resto (issue #127).

**Cosa:** rimossi i cinque `ConfigureAwait(false)`: tre in `ForEachAsync`, `SelectAsync` e `ToListAsync` di `CollectionExtensions`, due nel middleware `SwaggerBasicAuthenticationMiddleware`. Nessun cambio di comportamento.

**Dove:** `src/AppEngine/Extensions/CollectionExtensions.cs`, `src/AppEngine.Tools/Middleware/SwaggerBasicAuthenticationMiddleware.cs`.

**Verifica:** `dotnet build AppEngine.slnx -c Release`: 0 errori, 42 avvisi (stessa baseline di #176, nessuno nei file toccati); `dotnet test AppEngine.slnx -c Release --no-build`: 0 falliti su 8 progetti (118 + 76 + 45 + 29 + 21 + 16 + 18 + 16 superati).

---

### Test di mappatura HTTP completati in AppEngine.Results

**Perché:** la mappatura dei motivi di errore della vecchia copia interna non era coperta per 406, 408, 415 e 503, e i due casi di errore tecnico (database e rete) non erano distinti.

**Cosa:** la teoria `Mapping` copre tutti i motivi con il loro stato e la chiave di traduzione; nessun comportamento cambiato.

**Dove:** `tests/AppEngine.Results.Tests/ApiResultExtensionsTests.cs`.

**Verifica:** `dotnet test` su `AppEngine.Results.Tests`: 24 superati, 0 falliti.

---

### Rilascio 2.0.0

**Aggiunto:** pacchetti `AppEngine.Results`, `AppEngine.Errors`, `AppEngine.Localization` e `AppEngine.Serialization`, ciascuno con test, workflow di pubblicazione e README.

**Modificato:**

- `AppEngine.EFCore` restituisce `PaginatedList<T>` di `OperationResultTools` (`PageIndex` da zero) e rimuove `PagedResult<T>`.
- `AppEngine.Tools` non contiene più i tipi spostati nei nuovi pacchetti.
- `AppEngine.Validations` documenta in OpenAPI la validazione con 422. **Rottura:** `AppEngine.EFCore` e `AppEngine.Tools` sono alla 2.0.0; il codice che usa i tipi spostati deve referenziare i nuovi pacchetti.
- La guida di migrazione è in #153.

**Corretto:** `DateTimeOffset.ToTimeOnly` converte l'ora nel fuso richiesto.

---

## 2026-12-24

### Decisione sulla v2 registrata in un ADR

**Perché:** le motivazioni del refactoring stavano solo in appunti non versionati.

**Cosa:** nuovo ADR con contesto, decisione e conseguenze; la riga «Piano corrente» di `CLAUDE.md` rimanda all'ADR.

**Dove:** `docs/adr/0001-refactoring-di-appengine-in-engine.md`, `CLAUDE.md`.

**Verifica:** solo documentazione, build e test non rieseguiti.

---

### Rimozione dell'immagine inutilizzata

**Perché:** ogni pacchetto ha la sua icona e nessun progetto usava più `LibraryTools.png`.

**Cosa / Dove:** rimosso `LibraryTools.png` e il suo riferimento in `AppEngine.slnx`.

**Verifica:** build con 0 errori e 339 test superati.

---

### Paginazione con PaginatedList di OperationResultTools

**Perché:** un solo tipo di pagina tra `AppEngine.EFCore` e `AppEngine.Results` (decisione dell'utente).

**Cosa / Dove:** `GetPagedAsync` restituisce `PaginatedList<T>`; rimosso `PagedResult<T>`; `AppEngine.EFCore` dipende da `OperationResultTools` 1.0.39 (MIT). **Rottura:** `PageNumber` diventa `PageIndex` (da zero); `TotalPages` e `HasPreviousPage` non ci sono più.

**Verifica:** build con 0 errori e 42 avvisi, 339 test superati.

---

### Rimozione della copia interna di OperationResults

**Perché:** `AppEngine.Results` usa il pacchetto di Minerva; la copia in `AppEngine.Tools` riportava i messaggi delle eccezioni nella risposta.

**Cosa / Dove:**

- rimossi `src/AppEngine.Tools/OperationResults` (con `PaginatedList<T>`) e i relativi test;
- aggiornati README e descrizione di Tools. **Rottura:** il namespace `AppEngine.Tools.OperationResults` non esiste più;
- usare `AppEngine.Results` con `ToApiResponse`.

---

### Base di confronto del linter

**Perché:** sulle pull request verso `develop` il linter confrontava con `main` e poteva controllare file non toccati dalla pull request.

**Cosa / Dove:** in `.github/workflows/linter.yml`, `DEFAULT_BRANCH` è il branch di destinazione della pull request. Non ancora eseguito in CI.

---

### Errori di validazione con stato 422

**Perché:** il documento OpenAPI dichiarava `400`, ma i filtri di validazione rispondono `422`; `AppEngine.Results` rispondeva invece `400`.

**Cosa:** i filtri dichiarano `422` nel documento; `ToApiResponse` risponde `422` quando un `ClientError` porta errori di validazione (senza errori per campo resta `400`). Deroga annotata in `CLAUDE.md`.

**Dove:** `AppEngine.Validations`, `AppEngine.EFCore`, `AppEngine.Results` e i relativi test.

**Verifica:** build con 0 errori e 42 avvisi, 373 test superati. Il documento è stato verificato sui metadati degli endpoint, non sul file OpenAPI generato.

---

### Workflow di pubblicazione dei nuovi pacchetti

**Perché:** senza workflow `Tools` sarebbe stato pubblicato senza le funzioni spostate e senza i pacchetti che le sostituiscono.

**Cosa / Dove:** `.github/workflows/publish_serialization.yml`, `publish_localization.yml`, `publish_errors.yml` e `publish_results.yml`, sul modello di `publish_validation.yml`.

**Verifica:** pack in locale dei pacchetti; i workflow non sono stati eseguiti in CI.

---

### Nuovo pacchetto Results e correzione di ToTimeOnly

**Perché:** la copia interna di `OperationResults` riportava i messaggi delle eccezioni nella risposta HTTP; `DateTimeOffset.ToTimeOnly` ignorava il fuso indicato.

**Cosa / Dove:**

- creato `src/AppEngine.Results`, strato sottile sul pacchetto `OperationResultTools.AspNetCore.Http` 1.0.39: `AddApiResults`, `ToApiResponse`, chiavi di traduzione in `ErrorKeys`, eccezioni registrate nei log e mai restituite; test, README, icona e banner.
- Dependabot ignora le versioni major di `OperationResultTools`.
- In `AppEngine`, `ToTimeOnly(zone)` converte nel fuso indicato.

**Rotture:** `ToTimeOnly` con un fuso restituisce l'ora in quel fuso.

**Note:** la copia interna in `AppEngine.Tools` resta fino alla sua rimozione (#125) e continua a esporre i messaggi.

---

### Nuovi pacchetti Serialization, Localization ed Errors

**Perché:** `AppEngine.Tools` raccoglieva funzioni indipendenti; il gestore delle eccezioni mostrava tipo e messaggio anche in produzione e un JSON non valido poteva produrre un `500`.

**Cosa / Dove:**

- creati `src/AppEngine.Serialization`, `src/AppEngine.Localization` e `src/AppEngine.Errors`, con test, README, icona e banner (aggiornati anche `banner.png` e `banner-tools.png`);
- il codice è uscito da `AppEngine.Tools`. I convertitori lanciano `JsonException`;
- il fuso orario è risolto una volta per richiesta e `ClientTimeProvider` accetta un `TimeProvider`;
- i dettagli delle eccezioni escono solo in Development, le eccezioni non gestite vengono registrate nei log e le richieste annullate rispondono `499`.

**Rotture:** cambiano pacchetto e namespace (`AppEngine.Serialization`, `AppEngine.Localization`, `AppEngine.Errors`); `AddHttpJsonOptions` è in `AppEngine.Serialization`.

---

### SDK fissato, versioni centralizzate e lock file

**Perché:** la build usava l'SDK più recente installato (11, non LTS), le versioni dei pacchetti erano ripetute nei singoli progetti e il restore non era riproducibile.

**Cosa / Dove:**

- `global.json` richiede un SDK .NET 10;
- `Directory.Packages.props` raccoglie le versioni dei pacchetti e attiva i lock file, aggiunti per i quattro pacchetti e i quattro progetti di test;
- i workflow `publish*.yml` ripristinano con `--locked-mode`;
- aggiornata `AppEngine.slnx`, che elencava ancora `PLAN.md`.

**Verifica:** build Release senza errori (42 avvisi, come prima), 325 test superati, pacchetti risolti identici a prima. I workflow non sono stati eseguiti in CI.

**Note:** `Directory.Packages.props` è fuori dalle cartelle dei progetti: un cambio di versione avvia la pubblicazione perché modifica i `packages.lock.json` sotto `src/`.

---

### Commenti XML corretti

**Perché:** quattro commenti descrivevano un comportamento diverso da quello del codice.

**Cosa / Dove:** corretti `GetDescription` e `GetFlags` (`EnumExtensions.cs`), `HasValue` (`StringExtensions.cs`) e `AddPersistence` (`AppEngine.EFCore`); completati i commenti dei due interceptor e di `HttpContextEnricher`. In `AppEngine.Tools` corretti `AddHttpJsonOptions`, `ApiDocumentationTool`, `WriteNumberAsString`, `HasValue`, il middleware di Swagger, `CreateResponse`/`ToResponse`, `TryGetContent` e `ClaimExtensions.Update`.

**Verifica:** build Release senza errori (42 avvisi), 325 test superati.

---

### README riscritti e banner

**Perché:** i README erano in inglese, con la stessa introduzione generica e un albero di cartelle che non esisteva più.

**Cosa / Dove:** `README.md` e i README di `AppEngine.EFCore`, `AppEngine.Tools` e `AppEngine.Validations` riscritti in italiano, con esempi d'uso e note di comportamento; quattro banner in `docs/images/`. Aggiunto `.gitattributes` per la gestione delle fine riga.

**Verifica:** gli esempi compilano contro i pacchetti pubblicati sul feed (TinyAppEngine 1.0.69, EFCore 1.0.35, Tools 1.0.142, Validations 1.0.21) e le app di prova rispondono come descritto. Il codice delle librerie non è cambiato.

**Note:** banner e link usano URL assoluti su `main`, perché i README finiscono nei pacchetti NuGet: le immagini si vedono solo dopo il merge su `main`, e i pacchetti le mostrano dalla pubblicazione successiva. Il README di `TinyAppEngine` è quello della radice.

---

### Aggiornamento di Scalar.AspNetCore

**Perché:** la versione 2.21.0 era rimasta indietro di una versione maggiore.

**Cosa / Dove:** `src/AppEngine.Tools/AppEngine.Tools.csproj`: `Scalar.AspNetCore` da 2.21.0 a 3.6.0. Nessuna modifica al codice.

**Verifica:** su un clone pulito del branch, test 325 su 325 superati e nessun pacchetto vulnerabile in `AppEngine.Tools`; la pagina `/scalar`, servita da un'app di prova, risponde come con la 2.21.0.

**Note:** la 3.0.0 di Scalar non supporta più .NET 8 e 9 (il progetto usa .NET 10). Nessun test del progetto copre Scalar e la pagina non è stata provata in un browser.

---

### Descrizioni e tag dei pacchetti

**Perché:** i quattro pacchetti avevano la stessa descrizione generica e nessun tag di ricerca.

**Cosa / Dove:** `src/*/*.csproj`: `Description` specifica per ogni pacchetto e nuovo `PackageTags`.

**Verifica:** su un clone pulito del branch, build e test, e controllo dei metadati nei pacchetti creati con `dotnet pack`.

---

### Regole Git in CLAUDE.md

**Perché:** la riga sul Git non corrispondeva più alle regole del kit.

**Cosa / Dove:** `CLAUDE.md`, sezione «Generale»: commit locali senza conferma; push, PR, tag e rilasci solo con il via; merge delle PR all'utente.

**Verifica:** solo documentazione, nessuna build.

---

### Icone dei pacchetti

**Perché:** i quattro pacchetti usavano la stessa icona e non si distinguevano su NuGet.

**Cosa / Dove:**
- `src/*/icon.png`: un'icona per pacchetto (ingranaggio per il core, database per EFCore, chiave inglese per Tools, scudo per Validations); i `.csproj` includono la propria al posto di `LibraryTools.png`.

**Verifica:** su un clone pulito del branch, test 325 su 325 superati; `dotnet pack -c Release` crea i quattro pacchetti, e ognuno contiene la propria `icon.png`.

**Note:** al merge su `main` i workflow di pubblicazione pubblicano i quattro pacchetti, ancora in versione 1.0.x: la 2.0 è riservata all'engine v2.

---

### Aggiornamento delle dipendenze e di Dependabot

**Perché:** le PR di Dependabot puntavano a `main`, fuori dal flusso con `develop`, e proponevano versioni superate o di .NET non LTS.

**Cosa / Dove:**
- `src/`: EF Core, OpenApi e `JwtBearer` 10.0.16, `Scalar.AspNetCore` 2.21.0, `Swashbuckle.AspNetCore.SwaggerUI` 11.0.1 (salto di versione maggiore).
- `tests/`: `TestHost` ed EF Core Sqlite 10.0.16, `Microsoft.NET.Test.Sdk` 18.13.0, `xunit.runner.visualstudio` 4.0.2, `coverlet.collector` 10.1.1.
- `.github/dependabot.yml`: PR verso `develop`, messaggi `build(deps)`, ignorate le versioni maggiori dei pacchetti legati a .NET.

**Verifica:** su un clone pulito del branch, `dotnet build -c Release` con 0 errori e nessun nuovo avviso rispetto a `develop` (spariti i `NU1903`); test: 325 su 325 superati. Nessun pacchetto vulnerabile. SwaggerUI risponde 200 su pagina e risorse.

**Note:** la configurazione di Dependabot vale quando arriva su `main`, e richiede `develop` pubblicato su GitHub.

---

### Correzione della vulnerabilità di Microsoft.Bcl.Cryptography

**Perché:** la versione 10.0.2, portata da `Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.14 tramite `Microsoft.IdentityModel.*` 8.19.2, è vulnerabile a un blocco del servizio (CVE-2026-128145, GHSA-jhxf-6qff-p2jg, gravità alta). Aggiornare il solo `JwtBearer` alla 10.0.16 non basta.

**Cosa / Dove:**
- `src/AppEngine.Tools/AppEngine.Tools.csproj`: aggiunto il riferimento diretto a `Microsoft.Bcl.Cryptography` 10.0.16 (licenza MIT), che vale anche per chi installa `TinyAppEngine.Tools`.

**Verifica:** `dotnet build -c Release` con 0 errori e 42 avvisi, nessun `NU1903`. `dotnet list package --vulnerable --include-transitive`: nessun pacchetto vulnerabile negli 8 progetti. Test: 325 su 325 superati (Core 118, Validations 15, EFCore 73, Tools 119).

**Note:** il riferimento diretto si potrà togliere quando `JwtBearer` porterà da solo una versione corretta.

---

### Regole di sicurezza degli analyzer

**Perché:** allineare il progetto alle regole di sviluppo aggiornate, che chiedono che gli usi crittografici e di deserializzazione non sicuri facciano fallire la build.

**Cosa / Dove:**
- `.editorconfig`: aggiunte le severità di `CA5350`, `CA5351`, `CA5358`, `CA5379`, `CA5390`, `CA5403`, `CA2100`, `CA5369`, `CA5372`, `CA2300`, `CA2301`, `CA2302` (errore) e `CA5394` (avviso). Le impostazioni di stile non sono cambiate.

**Verifica:** `dotnet build -c Release` con 0 errori e 46 avvisi, nessuno dalle regole aggiunte. Test: 325 su 325 superati (Core 118, Validations 15, EFCore 73, Tools 119).

**Note:** tra gli avvisi c'è `NU1903` sul pacchetto transitivo `Microsoft.Bcl.Cryptography` 10.0.2 (gravità alta, GHSA-jhxf-6qff-p2jg), in `AppEngine.Tools` e `AppEngine.Tools.Tests`: corretto dall'intervento sopra.

---

## 2026-11-14

### Commenti XML sull'API pubblica

**Perché:** la regola di progetto richiede commenti XML in inglese su tutti i tipi e i membri pubblici; il warning `CS1591` era silenziato in attesa di questo lavoro (fase 3 del vecchio `PLAN.md`).

**Cosa / Dove:**
- Aggiunti commenti `<summary>` (e `<param>`, `<returns>` dove servono) in inglese in `AppEngine`, `AppEngine.EFCore`, `AppEngine.Tools` e `AppEngine.Validations`: entità e interfacce base, interceptor, repository e Unit of Work, servizi (utente corrente, JWT, fuso orario), estensioni di OpenAPI, risultati delle operazioni, convertitori di serializzazione, opzioni, routing e logging.
- Rimosso il `NoWarn` di `CS1591` da `src/Directory.Build.props`: da ora un membro pubblico senza commento è segnalato dal build.
- Rimosso un commento di codice morto in `ValidatorFilter.cs`.
- `CLAUDE.md`: aggiunte le sezioni delle regole copiate, delle scelte di progetto (engine v2) e delle eccezioni alle regole globali; rimossi `PLAN.md` e `.github/instructions/copilot.instructions.md`, sostituiti dalle issue del piano (#101) e dalle regole in `.claude/rules/`.

**Verifica:** `dotnet build -c Release` con 0 errori e 0 warning `CS1591`; restano 42 warning già presenti (analyzer `CA1304`, `CA1305`, `CA1310`, `CA1311`, `CA1805`, `CA1860`, `AD0001`, `AV0029`, `CS0618`, `CS8601`), non toccati da questo intervento. Test: 325 su 325 superati (Core 118, Validations 15, EFCore 73, Tools 119).

**Note:** `README.md` non è stato modificato perché non descrive le parti toccate; il suo albero delle cartelle è però datato (cita `TinyAppEngine`). Nessun file di versione cambiato; i commit sono stati creati il 2026-12-24.
