![AppEngine.Caching](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner-caching.png)

# TinyAppEngine.Caching

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Cache in memoria (L1) opzionale basata su [FusionCache](https://github.com/ZiggyCreatures/FusionCache).

Non fa parte del metapacchetto `TinyAppEngine`: si installa da solo.

## Funzionalità

- `AddEngineCaching`, per la cache predefinita e per quelle con nome, da configurazione e da codice;
- la validazione delle opzioni all'avvio;
- `CacheKeys`, per le chiavi che dipendono da tenant e utente.

Si usano direttamente i tipi di FusionCache (`IFusionCache`, `FusionCacheOptions`, `FusionCacheEntryOptions`).

## Installazione

Serve il **.NET 10 SDK**. Il pacchetto è sul feed privato BaGet: la configurazione di `nuget.config` è in [Installazione](https://github.com/AngeloDotNet/appengine/blob/main/docs/installazione.md).

```bash
dotnet add package TinyAppEngine.Caching
```

## Uso

```csharp
using AppEngine.Caching;

// Sezione "Caching" della configurazione, modificabile da codice (facoltativo)
builder.Services.AddEngineCaching(builder.Configuration, options => options.DefaultEntryOptions.Duration = TimeSpan.FromMinutes(10));

// In alternativa, solo da codice
builder.Services.AddEngineCaching(options =>
{
    options.CacheKeyPrefix = "shop:";
    options.DefaultEntryOptions.Duration = TimeSpan.FromMinutes(5);
});
```

`AddEngineCaching` registra `IFusionCache` e restituisce il builder di FusionCache.

### Leggere e scrivere

```csharp
public sealed class ProductService(IFusionCache cache)
{
    public ValueTask<string> GetNameAsync(int id, CancellationToken cancellationToken)
        => cache.GetOrSetAsync<string>(
            $"product:{id}",
            (_, token) => LoadNameAsync(id, token),
            tags: ["products"],
            token: cancellationToken);

    // Dopo una modifica salvata con successo
    public ValueTask RemoveAsync(int id, CancellationToken cancellationToken)
        => cache.RemoveAsync($"product:{id}", token: cancellationToken);
}
```

`RemoveByTagAsync("products")` rimuove tutte le voci con quel tag. Le chiamate concorrenti sulla stessa chiave assente eseguono la factory una volta sola.

### Cache con nome

Ogni cache con nome ha le proprie opzioni, lette da `Caching:<nome>`, e non eredita quelle della cache predefinita: prefisso e durata sono obbligatori anche per lei.

```csharp
builder.Services.AddEngineCaching("products", builder.Configuration);
builder.Services.AddEngineCaching("users", options =>
{
    options.CacheKeyPrefix = "shop:users:";
    options.DefaultEntryOptions.Duration = TimeSpan.FromMinutes(1);
});

// Servizio keyed, oppure IFusionCacheProvider.GetCache("products")
app.MapGet("/products/{id:int}", ([FromKeyedServices("products")] IFusionCache cache, int id) => cache.GetOrDefaultAsync<string>($"product:{id}"));
```

```json
{
  "Caching": {
    "products": {
      "CacheKeyPrefix": "shop:products:",
      "DefaultEntryOptions": { "Duration": "00:10:00" }
    }
  }
}
```

La cache predefinita non è necessaria per usare quelle con nome. Il nome non può essere vuoto, contenere `:`, coincidere con quello di un'opzione (per esempio `DefaultEntryOptions`) o ripetersi. Una sottosezione di `Caching` che non corrisponde a una cache registrata è una chiave sconosciuta per la cache predefinita.

### HybridCache

Per il codice che usa l'astrazione `HybridCache` di Microsoft, FusionCache offre un adattatore, da attivare sul builder:

```csharp
using ZiggyCreatures.Caching.Fusion;

builder.Services.AddEngineCaching(builder.Configuration).AsHybridCache();

// Per una cache con nome: servizio keyed con il nome della cache
builder.Services.AddEngineCaching("products", builder.Configuration).AsKeyedHybridCacheByCacheName();
```

`HybridCache` e `IFusionCache` leggono e scrivono le stesse voci, con lo stesso `CacheKeyPrefix`; `RemoveByTagAsync` invalida per entrambi. Senza l'attivazione `HybridCache` non è registrato.

Tramite `HybridCache` si impostano solo le opzioni previste da `HybridCacheEntryOptions` (durate e flag). Fail-safe, timeout della factory, eager refresh e le altre opzioni di FusionCache valgono da `DefaultEntryOptions`; per sceglierle sulla singola chiamata serve `IFusionCache`.

### Chiavi per tenant e utente

Un dato che dipende dal tenant o dall'utente deve averli nella chiave, altrimenti passa da uno all'altro. `CacheKeys` compone la chiave:

```csharp
CacheKeys.ForTenant(tenantId, "orders");             // t:{tenantId}:k:orders
CacheKeys.ForUser(userId, "orders");                 // u:{userId}:k:orders
CacheKeys.ForTenantUser(tenantId, userId, "orders"); // t:{tenantId}:u:{userId}:k:orders
```

- Gli identificativi non possono essere vuoti, superare 256 caratteri o contenere `:` e caratteri di controllo: in questi casi viene lanciata `ArgumentException`, senza il valore nel messaggio.
- Tenant e utente vanno presi da una fonte fidata (i claim dell'utente autenticato), mai da un valore scelto dal client.
- `CacheKeyPrefix` si aggiunge davanti a queste chiavi: distingue le applicazioni.
- I **tag** non sono separati per tenant: `RemoveByTag("orders")` rimuove le voci di tutti i tenant. Per limitarlo, metti il tenant nel tag (per esempio `$"{tenantId}:orders"`).

### Livello distribuito

Per condividere la cache tra più istanze c'è il pacchetto [TinyAppEngine.Caching.Redis](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Caching.Redis/README.md).

### Pacchetti che aggiungono L2 o backplane

Le opzioni del livello distribuito e del backplane sono rifiutate, salvo per la cache che un pacchetto aggiuntivo dichiara capace di usarle, con `AllowDistributedCacheSettings()` o `AllowBackplaneSettings()` sul builder. Sono estensioni per chi scrive quel pacchetto: non collegano né L2 né backplane.

## Configurazione

```json
{
  "Caching": {
    "CacheKeyPrefix": "shop:",
    "DefaultEntryOptions": {
      "Duration": "00:05:00",
      "IsFailSafeEnabled": true,
      "FailSafeMaxDuration": "01:00:00",
      "FactorySoftTimeout": "00:00:00.500",
      "EagerRefreshThreshold": 0.8
    }
  }
}
```

La sezione accetta le opzioni di `FusionCacheOptions`, con `DefaultEntryOptions` e `TagsDefaultEntryOptions`.

- Sono obbligatori `CacheKeyPrefix` e `DefaultEntryOptions:Duration`.
- Le durate si scrivono come `hh:mm:ss`: un numero da solo vale in giorni (`"30"` sono 30 giorni).
- L'applicazione non parte con un valore non valido, una chiave sconosciuta o una chiave di L2, backplane, auto-recovery o serializzazione.
- La validazione vale per la configurazione e per il delegato di `AddEngineCaching`, non per le modifiche fatte dopo con i metodi del builder (per esempio `WithOptions`).

### Opzioni della cache

Si impostano nella sezione `Caching` (o `Caching:<nome>`) o da codice.

| Opzione | Predefinito | Significato |
| --- | --- | --- |
| `CacheKeyPrefix` | nessuno, **obbligatorio** | Prefisso di tutte le chiavi |
| `DefaultEntryOptions` | vedi sotto | Opzioni usate da ogni voce |
| `TagsDefaultEntryOptions` | di FusionCache | Opzioni delle voci interne dei tag |
| `DisableTagging` | `false` | Disattiva i tag |
| `RemoveByTagBehavior` | `Expire` | Cosa fa la rimozione per tag: `Expire` o `Remove` |
| `SkipAutoCloneForImmutableObjects` | `true` | Non clona gli oggetti immutabili |
| `ReThrowOriginalExceptions` | `false` | Rilancia le eccezioni originali |
| `EnableSyncEventHandlersExecution` | `false` | Esegue i gestori degli eventi in modo sincrono |
| `IgnoreTimeoutsWhenDebugging` | `false` | Ignora i timeout con il debugger collegato |
| `EnableBestPracticesAdvisor` | `true` | Segnala nei log le configurazioni sconsigliate |
| `IncludeTagsInLogs`, `IncludeTagsInTraces`, `IncludeTagsInMetrics` | `false` | Aggiunge i tag a log, tracce e metriche (non metterci dati personali) |
| `FactorySyntheticTimeoutsLogLevel`, `FactoryErrorsLogLevel`, `FailSafeActivationLogLevel`, `EventHandlingErrorsLogLevel`, `IncoherentOptionsNormalizationLogLevel`, `MissingCacheKeyPrefixWarningLogLevel` | `Warning` | Livelli dei log |
| `PluginsInfoLogLevel` / `PluginsErrorsLogLevel` | `Information` / `Error` | Livelli dei log dei plugin |

`DefaultEntryOptionsProvider`, che sceglie le opzioni in base alla chiave, si imposta solo da codice.

### Opzioni delle voci

Valgono in `DefaultEntryOptions` e, da codice, sulla singola chiamata.

| Opzione | Predefinito | Significato |
| --- | --- | --- |
| `Duration` | nessuno, **obbligatorio** | Durata della voce |
| `MemoryCacheDuration` | vuoto | Durata in memoria, se diversa da `Duration` |
| `JitterMaxDuration` | `00:00:00` | Variazione casuale della durata, per non far scadere tutto insieme |
| `IsFailSafeEnabled` | `false` | Usa il valore scaduto se la factory fallisce |
| `FailSafeMaxDuration` | `1.00:00:00` | Per quanto il valore scaduto resta utilizzabile |
| `FailSafeThrottleDuration` | `00:00:30` | Attesa prima di riprovare la factory dopo un errore |
| `FactorySoftTimeout` | infinito | Oltre questo tempo restituisce il valore scaduto, se c'è |
| `FactoryHardTimeout` | infinito | Oltre questo tempo la factory va in errore |
| `AllowTimedOutFactoryBackgroundCompletion` | `true` | La factory scaduta continua in background e aggiorna la cache |
| `EagerRefreshThreshold` | vuoto | Frazione della durata (tra 0 e 1) dopo la quale la voce si aggiorna in background |
| `LockTimeout`, `MemoryLockTimeout` | infinito, vuoto | Attesa massima del lock contro le chiamate concorrenti |
| `Priority` | `Normal` | Priorità di rimozione quando la memoria è limitata |
| `Size` | vuoto | Dimensione della voce, per una memory cache con limite |
| `SkipMemoryCacheRead`, `SkipMemoryCacheWrite` | `false` | Salta la lettura o la scrittura in memoria |
| `AllowStaleOnReadOnly` | `false` | Le sole letture accettano il valore scaduto |
| `EnableAutoClone` | `false` | Restituisce una copia del valore. **Richiede un serializzatore**, che il pacchetto non include: senza, la lettura fallisce anche se l'avvio riesce |

Un timeout infinito si scrive `-00:00:00.001`. Le opzioni di L2, backplane, auto-recovery e serializzazione non sono ammesse in configurazione.

## Note e limiti

La cache è solo in memoria (L1), per singolo processo. Con più container o istanze:

- ognuna ha la sua copia, e la stessa voce può avere valori diversi;
- `RemoveAsync`, `RemoveByTagAsync` ed `ExpireAsync` agiscono solo sull'istanza che li esegue;
- la protezione dalle chiamate concorrenti vale per istanza: la factory può partire una volta in ciascuna;
- il riavvio svuota la cache.

Se serve coerenza tra istanze usa durate brevi, oppure aggiungi L2 e backplane con `TinyAppEngine.Caching.Redis`. In cache va solo ciò che si può ricostruire dalla fonte dei dati, e i dati sensibili solo se necessario.

## Compatibilità

- **Framework:** .NET 10 (`net10.0`), ASP.NET Core 10.
- **Dipendenze:** `ZiggyCreatures.FusionCache` 2.10.0, fissata in `Directory.Packages.props`.
- **Pacchetti AppEngine:** nessuno. Lo usa `TinyAppEngine.Caching.Redis`.

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
