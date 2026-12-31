![AppEngine.Idempotency.Redis](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner-idempotency-redis.png)

# TinyAppEngine.Idempotency.Redis

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Tiene su Redis le chiavi di [`TinyAppEngine.Idempotency`](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Idempotency/README.md), così più istanze dell'applicazione condividono le stesse chiavi e le risposte salvate sopravvivono a un riavvio.

---

## Funzionalità

- prenotazione atomica tra istanze diverse;
- prenotazione breve, rinnovata finché l'istanza che esegue la richiesta è viva;
- quota di spazio per utente, come con l'archivio in memoria;
- stessa sezione `Redis` di `TinyAppEngine.Caching.Redis`, senza dipendere dalla cache.

---

## Installazione

Serve il **.NET 10 SDK**. Il pacchetto è sul feed privato BaGet: la configurazione di `nuget.config` è in [Installazione](https://github.com/AngeloDotNet/appengine/blob/main/docs/installazione.md).

```bash
dotnet add package TinyAppEngine.Idempotency.Redis
```

---

## Uso

```csharp
using AppEngine.Idempotency;
using AppEngine.Idempotency.Redis;

builder.Services.AddEngineIdempotency(builder.Configuration);
builder.Services.AddEngineRedisIdempotencyStore(builder.Configuration);
```

`AddEngineRedisIdempotencyStore` sostituisce l'archivio in memoria, prima o dopo `AddEngineIdempotency`. Il resto (`UseEngineIdempotency`, `WithEngineIdempotency()`, risposte e impostazioni) è descritto nel README di `TinyAppEngine.Idempotency`.

---

## Configurazione

```json
{
  "Idempotency": {
    "KeyPrefix": "shop:",
    "ReservationSeconds": 60
  },
  "Redis": {
    "Host": "redis",
    "Port": 6379,
    "Password": "",
    "UseTls": false
  }
}
```

La password non va nel file: si passa con la variabile d'ambiente `Redis__Password`.

| Chiave | Predefinito | Significato |
| --- | --- | --- |
| `Idempotency:KeyPrefix` | nessuno, **obbligatorio** | Prefisso delle chiavi: uno per applicazione, uguale per tutte le sue istanze |
| `Idempotency:ReservationSeconds` | 60 | Durata della prenotazione di una richiesta in corso, da 1 a 3600; si rinnova ogni terzo di questo tempo |
| `Redis:Host` | nessuno, **obbligatorio** | Nome o indirizzo del server |
| `Redis:Port` | 6379 | Porta |
| `Redis:Password` | nessuno, **obbligatorio** | Password |
| `Redis:UseTls` | `false` | Connessione cifrata, da attivare se il traffico esce dalla rete interna |

`MaxStoredBytesPerUser` e `MaxResponseBodyBytes` valgono anche qui; `MemoryStoreMaxBytes` no. La sezione `Redis` accetta anche `HealthCheckTimeoutSeconds`, usata dal pacchetto di cache.

---

## Comportamento

- **Redis non raggiungibile:** la richiesta con la chiave riceve 503 e l'operazione non parte. L'applicazione si avvia comunque.
- **Istanza che si arresta a metà richiesta:** la chiave torna libera entro `ReservationSeconds`.
- **Operazione lunga:** la prenotazione viene rinnovata, al massimo per la durata della chiave.
- **Salvataggio della risposta fallito:** il rinnovo continua, così l'operazione già eseguita non viene ripetuta.

---

## Note e limiti

- Se l'istanza si arresta dopo aver scritto i dati ma prima di salvare la risposta, il nuovo tentativo ripete l'operazione. Dove non è accettabile serve anche un vincolo univoco nel database.
- Se Redis resta irraggiungibile per più di `ReservationSeconds` durante un'operazione, la prenotazione scade.
- Il server non deve rimuovere le chiavi per fare spazio: con `maxmemory`, usa la politica `noeviction`. Se condividi il server con la cache, valuta un'istanza separata.
- Le risposte salvate possono contenere dati personali: limita l'accesso al server.
- Il pacchetto usa script Lua e richiede un server singolo, non un cluster.

---

## Compatibilità

- **Framework:** .NET 10 (`net10.0`), ASP.NET Core 10.
- **Dipendenze:** `TinyAppEngine.Idempotency` e `StackExchange.Redis`.

---

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
