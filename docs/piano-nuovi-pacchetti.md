# Piano dei nuovi pacchetti

**Data:** 31/12/2026

**Origine:** analisi degli 8 progetti locali di IdentitySystem (`ISM.*`). Questo documento è autosufficiente: raccoglie ciò che serve agli sviluppi, senza rimandi a quel codice.

**Stato:** pianificazione. Nessuno dei pacchetti descritti è stato ancora sviluppato.

**Limiti dell'analisi:** sola lettura del codice, senza build né test. Le migration non sono state lette.

---

## Decisioni prese

- Sei pacchetti nuovi, tutti opzionali e fuori dal metapacchetto: `EFCore.SqlServer`, `EFCore.PostgreSQL`, `Storage`, `Storage.S3`, `Email` e `Configuration`.
- La lettura delle impostazioni Swagger da database passa da `TinyAppEngine.Configuration`, con effetto al riavvio.
- Oltre ai nuovi pacchetti si modifica `.OpenApi`, per poter esporre Swagger anche in produzione, protetto o aperto.
- La versione segue la [issue 386](https://github.com/AngeloDotNet/appengine/issues/386): la stessa di tutti gli altri pacchetti (proposta `7.0`), e la pubblicazione deve fallire se la versione esiste già.
- Lo storage compatibile con S3 (RustFS e MinIO) è un unico pacchetto.
- `TinyAppEngine.Email` parte da [MailKit.Custom](https://github.com/AngeloDotNet/MailKit.Custom). Se archiviare quel repository si valuta a fine lavori.
- Il template di IdentitySystem non si porta: ne esiste già una versione collegata ad AppEngine.
- Non ci sono dati né file da conservare.
- `ISM.Shared` e `ISM.EFCore` non si migrano: sono già coperti da `.EFCore`, `.EFCore.Repositories` e `.EFCore.UnitOfWork`.

---

## Da valutare

- **Licenza PostgreSQL:** `Npgsql` usa la licenza PostgreSQL, mentre `dipendenze.md` ammette per le dipendenze distribuite solo MIT o Apache-2.0. Serve una deroga prima di creare il pacchetto.
- **`MaxRetryAttempts` per l'invio email:** `ISM.Settings` lo prevedeva (default 10), `MailKit.Custom` non riprova. Si può aggiungere a `SmtpOptions`, con queste cautele:
  - default senza nuovi tentativi;
  - nuovo tentativo solo se il server di sicuro non ha accettato il messaggio (errore di connessione o di autenticazione transitorio, rifiuto temporaneo `4xx`);
  - nessun nuovo tentativo se l'esito è incerto, per esempio un timeout durante la trasmissione, per non spedire due volte.
- **Lettura da `appsettings.json` e da database**, dove possibile:

| Impostazioni | `appsettings.json` | Database | Note |
|---|---|---|---|
| Email, compreso `MaxRetryAttempts` | sì | sì | con `ISmtpSettingsProvider` |
| Storage S3 | sì | sì | richiede un provider analogo; credenziali cifrate |
| Storage su file system | sì | sì | cambiare la cartella radice a runtime rende irraggiungibili i file già salvati |
| Database (timeout, retry) | sì | sconsigliato | la connection string serve prima di poter leggere dal database |
| Swagger (`SwaggerSettings`) | sì, già presente | sì, con `TinyAppEngine.Configuration` | effetto al riavvio; password cifrata |

---

## Test

- Non è previsto un ambiente di test con server reali (SQL Server, PostgreSQL, RustFS, MinIO, SMTP), né in locale né nella CI.
- I test coprono ciò che non richiede un server; il comportamento contro i server reali resta non verificato.

---

## `TinyAppEngine.EFCore.SqlServer`

- Una sola registrazione, per esempio `AddSqlServerDbContext<TContext>(configuration)`.
- Opzioni validate all'avvio: nome della connection string, timeout, retry, errori transitori aggiuntivi, livello di compatibilità, assembly delle migration.
- Interceptor di AppEngine collegati automaticamente, se registrati.
- Log dei dati sensibili solo su richiesta esplicita e solo se `IHostEnvironment.IsDevelopment()`.
- **Dipendenze:** `TinyAppEngine.EFCore`, `Microsoft.EntityFrameworkCore.SqlServer`.

---

## `TinyAppEngine.EFCore.PostgreSQL`

- Come SQL Server, con `AddPostgreSqlDbContext<TContext>(configuration)`.
- Versione del server obbligatoria o rilevata dal provider, senza il vecchio default 13.
- **Dipendenze:** `TinyAppEngine.EFCore`, `Npgsql.EntityFrameworkCore.PostgreSQL`.

---

## Impostazioni database usate in IdentitySystem

| Impostazione | SQL Server | PostgreSQL |
|---|---|---|
| `MigrationAssembly` | vuoto | vuoto |
| `CompatibilityLevel` | 160 | non previsto |
| Versione del server | non prevista | `13.0` (superata) |
| `CommandTimeout` (secondi) | 180 | 180 |
| `MaxRetryCount` | 5 | 5 |
| `MaxRetryDelay` | 10 secondi | 10 secondi |
| `ErrorNumbersToAdd` | numeri di errore (`int`) | codici `SqlState` (`string`) |

Comportamenti da mantenere: query splitting (`SplitQuery`), query senza tracking come default (`NoTracking`), tabella di storico delle migration predefinita, interceptor di audit e soft delete. Con `NoTracking` come default, gli aggiornamenti devono chiedere il tracking in modo esplicito.

---

## Requisiti comuni ai pacchetti database

Derivano dai difetti riscontrati in `ISM.Database.*`:

- l'ambiente si legge da `IHostEnvironment`, mai da un'impostazione con default `Development`;
- nessun `LogTo(Console.WriteLine)` sempre attivo;
- `PendingModelChangesWarning` non va disattivato;
- timeout e retry validi in ogni ambiente;
- con il retry attivo le transazioni passano da `ExecuteInTransactionAsync`;
- nessuna dipendenza da funzioni di un solo provider nel codice comune (per esempio `newsequentialid()`);
- le violazioni dei vincoli si riconoscono con quanto già presente in AppEngine (`UniqueViolation`), senza `EntityFrameworkCore.Exceptions.*`.

---

## `TinyAppEngine.Storage`

### Contenuto

- Interfaccia `IFileStorage` con `SaveAsync`, `OpenReadAsync`, `DeleteAsync` ed `ExistsAsync`, tutti con `CancellationToken`.
- Implementazione su file system, con cartella radice configurabile e creazione delle cartelle.
- `SaveAsync` restituisce dimensione (`long`) e SHA-256, calcolato durante la copia.
- Nome fisico generato (GUID più estensione), nome originale conservato a parte.
- Validazione configurabile: estensioni ammesse, dimensione massima, firma del contenuto.
- Tipo MIME con `FileExtensionContentTypeProvider`, senza `MimeMapping`.
- **Dipendenze:** framework condiviso ed eventualmente `.Results.Abstractions`.

Estensioni ammesse in IdentitySystem, utili come esempio: `doc`, `docx`, `xls`, `xlsx`, `ppt`, `pptx`, `pdf`, `txt`, `jpeg`, `jpg`, `png`.

### Requisiti di sicurezza e correttezza

- Il percorso resta sempre dentro la cartella radice (test di path traversal).
- La validazione deve essere davvero eseguita: un attributo DataAnnotations senza `AddValidation()` non lo è.
- Un nome senza estensione viene rifiutato senza eccezioni.
- L'hash non va calcolato su uno stream già consumato.
- Un file mancante produce un esito "non trovato", non un errore.
- Scrittura atomica tramite file temporaneo.

---

## `TinyAppEngine.Storage.S3`

- Implementa lo stesso `IFileStorage` con `AWSSDK.S3` (Apache-2.0).
- Destinazioni: RustFS (riferimento) e MinIO (installazioni esistenti; il repository del server risulta archiviato).
- Endpoint, bucket e credenziali configurabili; le credenziali arrivano dai segreti dell'applicazione.
- Punti di attenzione, non verificati su un server: indirizzamento *path-style* e calcolo dei checksum dell'SDK.

---

## `TinyAppEngine.Email`

### Base: `MailKit.Custom` (commit `9db0e4a`)

Già presenti: registrazione con Options validate all'avvio, `IEmailSender`, testo o HTML, `Cc`, `Bcc`, `ReplyTo`, allegati, mittente predefinito, factory del client sostituibile, test.

### Modifiche

- **Impostazioni a runtime** con `ISmtpSettingsProvider`:

```csharp
public interface ISmtpSettingsProvider
{
    ValueTask<SmtpOptions> GetAsync(CancellationToken cancellationToken = default);
}
```

- Provider predefinito su `IOptionsMonitor<SmtpOptions>`; l'applicazione può registrarne uno su database o per tenant, con la propria cache.
- Sender scoped e validazione, con le stesse regole, anche delle impostazioni lette a runtime.
- `StartTls` come default al posto di `Auto`, che sulla porta 587 usa TLS solo se il server lo offre.
- Password nel database sempre cifrata, per esempio con Data Protection, e mai restituita dalle API.
- **Secondarie:** immagini inline, header personalizzati, testo alternativo all'HTML, health check SMTP.

### Modello SMTP di `ISM.Settings`, per l'esempio di provider su database

| Entità | Campi |
|---|---|
| `Smtp` | `Id`, `Host`, `Port` (default 25), `Sender` (formato `Nome <indirizzo>`), `MaxRetryAttempts` (default 10), soft delete |
| `SmtpAuth` | `Id`, `Security` (`SecureSocketOptions`, salvato come stringa), `Username`, `Password`, `SmtpOptionId`, soft delete |

Relazione uno a uno, con cancellazione a cascata. Per l'esempio conviene un'unica entità.

---

## Spunti dalla Storage API

Da usare come esempio o documentazione, non dentro il pacchetto.

- **Endpoint** con versioning: `GET /files/v1`, `GET /files/v1/{id}`, `POST /files/v1?documentType=...` (`multipart/form-data` con `File` e `Description`), `DELETE /files/v1/{id}`.
- **Entità `Document`:** `FileName`, `Path`, `Size`, `ContentType`, `DocumentType` (`None`, `Document`, `Image`, salvato come stringa), `DocumentHash`, `rowversion`, audit e soft delete.
- **Percorsi:** `Uploads/{anno}/{mese}/{Images|Documents|Others}/{guid}{estensione}`, con data UTC.
- **Risposte con file:** `.Results` gestisce già `StreamFileContent`.
- **CORS:** esporre `Content-Disposition` al browser, con un elenco esplicito di origini.
- **Antiforgery:** disabilitato sull'upload; va fatto solo con un'autenticazione che non usa i cookie.
- **Log:** escludere da Serilog le richieste `OPTIONS`, i documenti OpenAPI, `favicon.ico`, `robots.txt`, `sitemap.txt` e `/.well-known/traffic-advice`.
- **Descrizione del file:** veniva ricevuta ma non salvata.
- **Upload a blocchi:** solo un'idea (`TODO`), riferimento [WebApiUploaderSample](https://github.com/marcominerva/WebApiUploaderSample).
- **Altro riferimento:** [StorageProviders](https://github.com/marcominerva/StorageProviders).

### Da non ripetere nell'esempio

- Endpoint senza autenticazione.
- Soft delete senza query filter, con il file fisico eliminato.
- File salvato prima del database senza pulizia in caso di errore.
- Percorso interno restituito nell'elenco.
- Valori numerici arbitrari accettati per `documentType`.

---

## Configurazione su database

### Come si leggono oggi le impostazioni in AppEngine

Verifica del 31/12/2026 sui sorgenti in `src` (branch `feature/custom-failure-reasons`).

| Gruppo | Impostazioni | Da database, senza modificare i pacchetti |
|---|---|---|
| Legate a `IConfiguration` | `JwtBearerSettings`, `KeycloakSettings`, `IdentityOptions`, `FusionCacheOptions`, `RedisConnectionOptions`, `CorrelationIdSettings`, `HealthCheckSettings`, `IdempotencySettings`, `IdempotencyRedisOptions`, `LicensingOptions`, `PermissionOptions`, `ApiDocsSettings` | sì, con un provider di configurazione |
| Passate dall'applicazione | `SwaggerSettings`, `ScalarSettings`, `AppSettings`, `OpenApiOptionSettings`, `ApiPoliciesSettings` | sì, se l'applicazione le legge da `IConfiguration` |
| Solo da codice | `PagingOptions`, `TenantOptions`, `RateLimitingOptions`, `SecurityHeadersOptions`, `ApiResultOptions`, `ValidationOptions`, `OpenApiOperationOptions` | serve il binding nell'applicazione o un nuovo overload con `IConfiguration` |
| Da non spostare | `PermissionModelOptions` (cambia il modello EF Core), connection string del database di configurazione | no |

### `TinyAppEngine.Configuration`

- Un provider di configurazione (`IConfigurationSource`) che legge dal database chiavi nello stesso formato di `appsettings.json` (`Sezione:Chiave`).
- Non contiene le classi di impostazioni degli altri pacchetti e non li referenzia: così non trascina quelli opzionali.
- Va aggiunto a `builder.Configuration` prima della registrazione degli altri servizi.
- Precedenza suggerita: `appsettings.json`, poi database, poi variabili d'ambiente.
- Segreti cifrati nel database.

### Protezione di Swagger UI

Requisito: si deve poter scegliere tra Swagger UI protetta da utente e password e Swagger UI accessibile a chiunque.

- La scelta esiste già in `.OpenApi`: `SwaggerSettings.RequireAuthentication`, con `UserName` e `Password`.
- Da `appsettings.json` funziona oggi; da database con `TinyAppEngine.Configuration`, con effetto al riavvio.
- L'applicazione non deve impostare `RequireAuthentication` nel codice: se è `true` nell'argomento di `MapDocumentationTool` o nelle opzioni registrate, la protezione resta attiva.
- **Modifica da fare a `.OpenApi`:** Swagger deve poter essere accessibile a chiunque anche in produzione. Oggi `OpenApi:Exposure` ammette `Development` (default), `None` e `Authenticated`; serve un nuovo valore, per esempio `Public`, che esponga documento e UI in ogni ambiente.
- La scelta tra protetto e aperto deve valere insieme per la UI e per il documento OpenAPI.
- Il default resta `Development`: l'esposizione pubblica va richiesta in modo esplicito e segnalata nel README, perché rende visibile a chiunque l'intera superficie delle API.

### Limiti

- **Modifiche a runtime:** quasi tutti i pacchetti usano `IOptions<T>`, che non si aggiorna; una modifica ha effetto al riavvio. Fa eccezione `ApiDocsSettings` (`IOptionsMonitor`). Per l'aggiornamento a caldo va modificato ogni pacchetto interessato.
- **Chiavi sconosciute:** diversi pacchetti usano `ErrorOnUnknownConfiguration`, quindi una chiave sbagliata nel database genera un errore.
- **Sicurezza:** chi può scrivere la tabella può cambiare chiavi JWT, server Keycloak e permessi. Per le impostazioni di sicurezza valutare se escluderle o limitare la scrittura.
- **Email:** il provider copre la lettura da database; `ISmtpSettingsProvider` resta utile per le impostazioni per tenant e per la lettura a ogni invio.

### Se si espongono API per modificare le impostazioni

Difetti di `ISM.Settings` da non ripetere:

- endpoint anonimi;
- password salvate e restituite in chiaro;
- nessuna validazione degli input;
- aggiornamento con una seconda istanza della stessa entità già tracciata, che genera un'eccezione in EF Core e perderebbe i dati di audit;
- identificativo di un record collegato accettato dal client senza verifica;
- dati di seed con `Guid.NewGuid()`, che cambiano il modello a ogni avvio.

---

## Ordine di lavoro

1. Chiudere il lavoro sui motivi di errore personalizzati (IdentitySystem usava `1001` per `NotAvailable`, con risposta `501`).
2. Allineare il piano alla issue 386.
3. `EFCore.SqlServer`.
4. `EFCore.PostgreSQL`, dopo la decisione sulla licenza.
5. `Storage`, con test di sicurezza.
6. `Storage.S3`.
7. `Email` (parte da codice pronto: si può anticipare).
8. `Configuration` (l'ordine rispetto agli altri si può cambiare).
9. Modifica a `.OpenApi` per Swagger in produzione (indipendente dagli altri punti).
10. Valutare l'archiviazione di `MailKit.Custom`.

## Da aggiornare a fine sviluppo

- `docs/pacchetti.md`.
- La [wiki](http://wiki.aepserver.it/appengine/intro).
- La tabella dei pacchetti della skill `kit:appengine` (il kit `claude-config` si aggiorna al termine di questi sviluppi), altrimenti i nuovi pacchetti non vengono proposti.
- Il template collegato ad AppEngine (già in fase di aggiornamento), perché usi i nuovi pacchetti.

---

Per ogni pacchetto valgono le regole del repository: README in italiano, commenti XML in inglese, versioni centralizzate, lock file, test.
