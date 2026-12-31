![AppEngine.Idempotency](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner-idempotency.png)

# TinyAppEngine.Idempotency

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Evita che una richiesta inviata due volte, per esempio dopo un timeout o un doppio clic, esegua due volte l'operazione: con la stessa `Idempotency-Key` il client riceve la risposta già prodotta.

---

## Funzionalità

- attivazione per endpoint, su minimal API e controller MVC;
- risposta salvata per utente, host, metodo e percorso, con il tenant se configurato;
- prenotazione atomica: due richieste contemporanee eseguono l'operazione una volta sola;
- archivio in memoria, sostituibile con un'implementazione di `IIdempotencyStore`.

---

## Installazione

Serve il **.NET 10 SDK**. Il pacchetto è sul feed privato BaGet: la configurazione di `nuget.config` è in [Installazione](https://github.com/AngeloDotNet/appengine/blob/main/docs/installazione.md).

```bash
dotnet add package TinyAppEngine.Idempotency
```

---

## Uso

```csharp
using AppEngine.Idempotency;

builder.Services.AddEngineIdempotency(builder.Configuration);

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();
app.UseEngineIdempotency(); // dopo l'autorizzazione e prima di chi legge il corpo della richiesta

app.MapPost("/orders", CreateOrderAsync)
    .RequireAuthorization()
    .WithEngineIdempotency();
```

`UseEngineIdempotency` va dopo `UseAuthorization`. Se sta prima, le richieste agli endpoint che richiedono autorizzazione vanno in errore: un rifiuto verrebbe salvato e una risposta salvata verrebbe ripetuta senza controllare i permessi.

Una risposta ripetuta non riesegue l'endpoint, quindi neanche i controlli scritti al suo interno.

`WithEngineIdempotency` vale anche per un gruppo di endpoint. Nei controller MVC si usa l'attributo, sull'azione o sulla classe:

```csharp
[HttpPost]
[Authorize]
[EngineIdempotency]
public Task<IActionResult> CreateAsync(CreateOrderRequest request) => ...;
```

Sugli endpoint minimal API l'attributo da solo non basta: l'applicazione non parte e chiede `WithEngineIdempotency()`.

Il client genera una chiave nuova, per esempio un UUID, per ogni operazione e la ripete solo quando ritenta la stessa operazione:

```http
POST /orders
Idempotency-Key: "8e03978e-40d5-43e8-bc93-6894a57f9324"
```

La chiave si accetta con o senza virgolette, con al massimo 128 caratteri tra lettere e numeri ASCII, `-`, `_` e `.`.

---

## Comportamento

| Caso | Esito |
| --- | --- |
| Intestazione assente | esecuzione normale |
| Metodo `GET`, `HEAD`, `OPTIONS` o `TRACE` | esecuzione normale, senza deduplica |
| Richiesta anonima | esecuzione normale, senza deduplica |
| Stessa chiave, stessa richiesta | risposta salvata |
| Stessa chiave, query o corpo diversi | 422 |
| Prima richiesta ancora in corso | 409 |
| Chiave non valida o ripetuta | 400, operazione non eseguita |
| Risposta sotto 500 | salvata, salvo 408, 409, 425 e 429 |
| Risposta 408, 409, 425, 429, 5xx o eccezione | chiave liberata |
| Risposta oltre il limite di dimensione | inviata al primo tentativo; i successivi ricevono 409 |
| Archivio non disponibile, pieno o quota dell'utente esaurita | 503, operazione non eseguita |

Le risposte di errore del pacchetto sono `ProblemDetails`, con il titolo `ERROR_IDEMPOTENCY_…`.

La stessa chiave usata su un altro host, metodo o percorso, anche solo `/orders/1/pay` e `/orders/2/pay`, o da un altro utente, è una richiesta diversa.

---

## Utente

La deduplica vale per gli utenti autenticati. L'utente si riconosce dal claim `sub` oppure da quello di identificativo (`NameIdentifier`), insieme all'emittente del token. Un altro claim si indica con `UserIdClaimType`.

Se un utente autenticato invia la chiave ma non ha il claim, la richiesta fallisce con un errore 500, descritto nei log, e l'operazione non parte.

---

## Applicazioni multi-tenant

La chiave deve restare separata per tenant, altrimenti lo stesso utente che la riusa in un altro tenant riceve la risposta del primo. L'host della richiesta è sempre incluso, quindi un tenant per sottodominio è già separato; così pure un tenant nel percorso. Negli altri casi:

- tenant nel token: elenca il claim in `ScopeClaimTypes`, per esempio `tenant_id`;
- tenant scelto con un'intestazione: elencala in `ScopeHeaderNames`, per esempio `X-Tenant`.

Vanno elencati solo valori che restano uguali quando il client ritenta: un'intestazione che cambia a ogni invio farebbe eseguire di nuovo l'operazione.

Dietro un reverse proxy serve `UseForwardedHeaders`, con i proxy fidati, perché l'host sia quello del client.

---

## Configurazione

```json
{
  "Idempotency": {
    "HeaderName": "Idempotency-Key",
    "KeyLifetimeHours": 24,
    "MaxResponseBodyBytes": 1048576,
    "MemoryStoreMaxBytes": 104857600,
    "MaxStoredBytesPerUser": 10485760,
    "KeyPrefix": null,
    "ReservationSeconds": 60,
    "UserIdClaimType": null,
    "ScopeClaimTypes": [],
    "ScopeHeaderNames": [],
    "AdditionalReplayedHeaders": []
  }
}
```

| Chiave | Predefinito | Significato |
| --- | --- | --- |
| `HeaderName` | `Idempotency-Key` | Intestazione della richiesta con la chiave |
| `KeyLifetimeHours` | 24 | Durata di chiave e risposta, da 1 a 720 ore |
| `MaxResponseBodyBytes` | 1048576 (1 MB) | Corpo di risposta più grande che viene salvato, al massimo 100 MB |
| `MemoryStoreMaxBytes` | 104857600 (100 MB) | Spazio dell'archivio in memoria |
| `MaxStoredBytesPerUser` | 10485760 (10 MB) | Spazio dell'archivio che un solo utente può occupare |
| `KeyPrefix` | vuoto | Prefisso delle chiavi in un archivio condiviso |
| `ReservationSeconds` | 60 | Durata della prenotazione rinnovabile di un archivio condiviso, da 1 a 3600 |
| `UserIdClaimType` | vuoto | Claim che identifica l'utente |
| `ScopeClaimTypes` | vuoto | Claim che separano le chiavi, per esempio il tenant |
| `ScopeHeaderNames` | vuoto | Intestazioni della richiesta che separano le chiavi |
| `AdditionalReplayedHeaders` | vuoto | Altre intestazioni di risposta da salvare e ripetere |

Con la risposta salvata si ripetono `Content-Type`, `Content-Language`, `Content-Disposition`, `Location`, `ETag` e le intestazioni aggiunte. `Set-Cookie`, `Content-Encoding`, `Content-Length` e le intestazioni di connessione non si possono aggiungere.

---

## Avvio ed errori di configurazione

L'applicazione non parte se:

- un valore non è ammesso o la sezione ha una chiave sconosciuta;
- manca `AddEngineIdempotency`;
- un endpoint è marcato e manca `UseEngineIdempotency`.

Una richiesta a un endpoint marcato fallisce, senza eseguire l'operazione, se `UseEngineIdempotency` sta prima dell'autenticazione, prima di `UseAuthorization` su un endpoint che richiede autorizzazione, o su un ramo della pipeline che la richiesta non attraversa.

---

## Note e limiti

- L'archivio in memoria vale per **un solo container** e si svuota al riavvio. Con più istanze serve un archivio condiviso, come [`TinyAppEngine.Idempotency.Redis`](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Idempotency.Redis/README.md).
- Quando il client si disconnette l'operazione prosegue: nell'endpoint `RequestAborted` viene annullato solo dal timeout della richiesta (`UseRequestTimeouts`), che libera la chiave. In questo modo il nuovo tentativo trova il risultato.
- La risposta viene trattenuta e inviata a operazione finita: sugli endpoint marcati non si fa streaming.
- La risposta salvata passa di nuovo da autenticazione e autorizzazione, ma non dai controlli fatti dentro l'endpoint.
- Se `UseResponseCompression` sta dopo `UseEngineIdempotency`, la risposta compressa non viene salvata: va messo prima.
- Un corpo `multipart` con un separatore diverso a ogni invio risulta una richiesta diversa (422).
- Il percorso distingue maiuscole e minuscole: un nuovo tentativo deve usare lo stesso indirizzo.
- Le risposte salvate possono contenere dati personali: restano in memoria per tutta la durata della chiave.

---

## Compatibilità

- **Framework:** .NET 10 (`net10.0`), ASP.NET Core 10.
- **Dipendenze:** nessuna oltre ad ASP.NET Core.

---

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
