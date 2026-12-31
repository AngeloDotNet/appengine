![AppEngine.Caching.Redis](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner-caching-redis.png)

# TinyAppEngine.Caching.Redis

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Aggiunge Redis a [TinyAppEngine.Caching](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Caching/README.md): livello distribuito (L2), backplane tra le istanze e serializzazione con `System.Text.Json`.

## Funzionalità

- `WithEngineRedis`, per aggiungere Redis alla cache predefinita e a quelle con nome, da configurazione e da codice;
- livello distribuito (L2) e backplane tra le istanze;
- serializzazione con `System.Text.Json`;
- controllo di salute del server per `/health/ready`, con stato `Degraded` se non risponde;
- validazione delle opzioni di connessione all'avvio.

## Installazione

Serve il **.NET 10 SDK**. Il pacchetto è sul feed privato BaGet: la configurazione di `nuget.config` è in [Installazione](https://github.com/AngeloDotNet/appengine/blob/main/docs/installazione.md).

```bash
dotnet add package TinyAppEngine.Caching.Redis
```

Serve quando più istanze o container devono condividere la cache. Con una sola istanza basta `TinyAppEngine.Caching`.

## Uso

```csharp
using AppEngine.Caching;
using AppEngine.Caching.Redis;

builder.Services.AddEngineCaching(builder.Configuration).WithEngineRedis(builder.Configuration);

// Vale anche per una cache con nome
builder.Services.AddEngineCaching("products", builder.Configuration).WithEngineRedis(builder.Configuration);
```

La connessione si può impostare o completare da codice con `WithEngineRedis(builder.Configuration, options => ...)` o `WithEngineRedis(options => ...)`.

## Configurazione

```json
{
  "Redis": {
    "Host": "redis",
    "Port": 6379,
    "Password": "CHANGE-ME-placeholder",
    "UseTls": false,
    "HealthCheckTimeoutSeconds": 5
  }
}
```

| Chiave | Predefinito | Significato |
| --- | --- | --- |
| `Host` | nessuno, **obbligatorio** | Nome o indirizzo del server |
| `Port` | `6379` | Porta |
| `Password` | nessuna, **obbligatoria** | Password del server |
| `UseTls` | `false` | Cifra la connessione: obbligatorio se il traffico esce dalla rete interna |
| `HealthCheckTimeoutSeconds` | `5` | Secondi dopo i quali il controllo di salute rinuncia |

- La password non va in un file versionato: passala con la variabile d'ambiente `Redis__Password` o da un archivio di segreti.
- L'applicazione non parte se manca un valore, se è fuori dai limiti o se la sezione ha una chiave sconosciuta. I messaggi di validazione non riportano i valori.
- Tutte le cache usano la stessa istanza di Redis.
- Sono supportati un server singolo e la sola password: niente utenti ACL, Sentinel o Cluster.

Con il pacchetto, la cache accetta nella sezione `Caching` (o `Caching:<nome>`) le opzioni del livello distribuito, del backplane e dell'auto-recovery, per esempio `DefaultEntryOptions:DistributedCacheDuration`. `EnableAutoClone` funziona, perché il serializzatore è registrato.

### Più applicazioni sullo stesso Redis

`CacheKeyPrefix` separa sia le chiavi sia le notifiche: ogni applicazione deve avere il suo. Il canale del backplane è il prefisso, salvo che si imposti `BackplaneChannelPrefix`. Le istanze di una stessa applicazione devono avere lo stesso prefisso.

Il prefisso separa i dati, non li protegge: chi ha la password di Redis legge le voci di tutte le applicazioni.

## Controllo di salute

`AddEngineRedisCheck` aggiunge agli health check di ASP.NET Core un `PING` al server configurato con `WithEngineRedis`. Con [TinyAppEngine.HealthChecks](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.HealthChecks/README.md):

```csharp
builder.Services.AddEngineCaching(builder.Configuration).WithEngineRedis(builder.Configuration);

builder.Services.AddEngineHealthChecks(builder.Configuration)
    .AddEngineRedisCheck();
```

- Il controllo si chiama `redis`; il nome si cambia con `AddEngineRedisCheck("cache")`.
- Se Redis non risponde entro `HealthCheckTimeoutSeconds` il risultato è `Degraded`, non `Unhealthy`: la cache continua a funzionare con il livello in memoria e `/health/ready` risponde `200`.
- Il controllo apre una connessione propria, in aggiunta a quelle della cache e del backplane.
- Funziona anche senza TinyAppEngine.HealthChecks, con `AddHealthChecks()`. Serve sempre `WithEngineRedis`, che legge la connessione: senza, l’applicazione non parte.

## Note e limiti

- L'invalidazione tra istanze non è immediata: la notifica arriva poco dopo la scrittura.
- I valori devono essere serializzabili con `System.Text.Json`.
- Redis va usato solo come cache: ciò che contiene deve essere ricostruibile dalla fonte dei dati.
- Le voci in Redis non sono cifrate: metti dati sensibili solo se necessario, e tieni il server sulla rete interna.

## Compatibilità

- **Framework:** .NET 10 (`net10.0`), ASP.NET Core 10.
- **Dipendenze:** `Microsoft.Extensions.Caching.StackExchangeRedis` 10.0.16; `ZiggyCreatures.FusionCache.Backplane.StackExchangeRedis` e `ZiggyCreatures.FusionCache.Serialization.SystemTextJson` 2.11.0, fissate in `Directory.Packages.props`.
- **Pacchetti AppEngine:** `TinyAppEngine.Caching`.

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
