![AppEngine.HealthChecks](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner-healthchecks.png)

# TinyAppEngine.HealthChecks

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Endpoint di *liveness* e *readiness* per ASP.NET Core, con il controllo del database per Entity Framework Core.

Non fa parte del metapacchetto `TinyAppEngine`: si installa da solo.

---

## Funzionalità

- `/health/live`: dice che il processo risponde, senza eseguire controlli;
- `/health/ready`: esegue tutti i controlli registrati e dice se l'applicazione può ricevere richieste;
- `AddEngineDatabaseCheck<TContext>`: verifica che il database di un `DbContext` sia raggiungibile, con un tempo massimo;
- API key opzionale sulla readiness;
- percorsi, accesso anonimo e timeout configurabili, validati all'avvio.

---

## Installazione

Serve il **.NET 10 SDK**. Il pacchetto è sul feed privato BaGet: la configurazione di `nuget.config` è in [Installazione](https://github.com/AngeloDotNet/appengine/blob/main/docs/installazione.md).

```bash
dotnet add package TinyAppEngine.HealthChecks
```

---

## Uso

```csharp
using AppEngine.HealthChecks;

builder.Services.AddEngineHealthChecks(builder.Configuration)
    .AddEngineDatabaseCheck<ShopDbContext>();

var app = builder.Build();

app.MapEngineHealthChecks();
```

`AddEngineHealthChecks` restituisce l'`IHealthChecksBuilder` di ASP.NET Core: ogni controllo aggiunto, anche tuo, entra in `/health/ready`.

`MapEngineHealthChecks` richiede `AddEngineHealthChecks`: con il solo `AddHealthChecks()` l'applicazione non parte, perché la sezione `HealthChecks`, chiave di accesso compresa, non verrebbe letta.

```csharp
builder.Services.AddEngineHealthChecks(builder.Configuration)
    .AddEngineDatabaseCheck<ShopDbContext>()
    .AddEngineDatabaseCheck<AuditDbContext>("audit")
    .AddCheck<PaymentGatewayHealthCheck>("payments");
```

Con più `DbContext` ogni controllo vuole un nome diverso; quello predefinito è `database`.

---

## Risposte

La risposta è solo lo stato, in testo semplice, e non entra nell'output cache dell'applicazione.

| Stato | Codice | Significato |
|---|---|---|
| `Healthy` | `200` | tutti i controlli sono riusciti |
| `Degraded` | `200` | l'applicazione funziona, ma un controllo segnala un problema |
| `Unhealthy` | `503` | almeno un controllo è fallito |

Il motivo di un fallimento si legge nei log, non nella risposta.

---

## Configurazione

```json
{
  "HealthChecks": {
    "LivePath": "/health/live",
    "ReadyPath": "/health/ready",
    "AllowAnonymous": true,
    "DatabaseTimeoutSeconds": 5,
    "ApiKey": "",
    "ApiKeyHeader": "X-Health-Key"
  }
}
```

| Chiave | Predefinito | Descrizione |
|---|---|---|
| `LivePath` | `/health/live` | percorso di liveness; inizia con `/`, senza parametri di route |
| `ReadyPath` | `/health/ready` | percorso di readiness, diverso dal precedente |
| `AllowAnonymous` | `true` | gli endpoint non richiedono autorizzazione; con `false` richiedono un utente autenticato |
| `DatabaseTimeoutSeconds` | `5` | tempo massimo del controllo del database |
| `ApiKey` | vuoto | chiave richiesta da `/health/ready`; vuota, non si chiede. È un segreto, di almeno 32 caratteri |
| `ApiKeyHeader` | `X-Health-Key` | intestazione che porta la chiave |

Una chiave sconosciuta o un valore non valido fermano l'avvio. La configurazione si può completare da codice:

```csharp
builder.Services.AddEngineHealthChecks(builder.Configuration, settings => settings.DatabaseTimeoutSeconds = 2);
```

---

## Sicurezza

- Per impostazione predefinita gli endpoint sono **anonimi**, anche se l'applicazione protegge tutto il resto, così orchestratori e load balancer funzionano senza credenziali.
- `/health/ready` interroga il database a ogni chiamata: conviene non esporlo a Internet. Il modo più semplice è non inoltrare `/health` dal reverse proxy. Senza proxy si può rispondere solo sulla porta locale di una rete interna:

```csharp
app.UseWhen(
    context => context.Request.Path.StartsWithSegments("/health") && context.Connection.LocalPort != 8081,
    branch => branch.Run(context =>
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return Task.CompletedTask;
    }));
```

`RequireHost` da solo non basta: controlla l'intestazione `Host`, che il client può scrivere come vuole.

- Per richiedere un utente autenticato basta impostare `AllowAnonymous` a `false`; l'applicazione deve avere autenticazione e autorizzazione registrate. Per una policy precisa si aggiunge da codice, e vale anche con `AllowAnonymous` a `true`, come l'autorizzazione di un gruppo che contiene gli endpoint:

```csharp
app.MapEngineHealthChecks().RequireAuthorization("Operations");
```

- Se il monitor sta fuori dalla rete interna, `/health/ready` si protegge con una **API key**. La chiave è un segreto: in `appsettings.json` resta vuota e il valore arriva dalla variabile d'ambiente `HealthChecks__ApiKey` (in sviluppo dagli User Secrets).
  - Il monitor la invia nell'intestazione `X-Health-Key`, o in quella indicata da `ApiKeyHeader`; se manca o è sbagliata la risposta è `401` e nessun controllo viene eseguito.
  - `/health/live` non la chiede.
  - La chiave ha almeno 32 caratteri ASCII stampabili, senza spazi; altrimenti l'applicazione non parte. Si usa una chiave casuale, per esempio generata con `openssl rand -hex 32`, e solo su HTTPS.
  - Per cambiarla si aggiorna la variabile e si riavvia l'applicazione.
  - Con `AllowAnonymous` a `false` servono sia l'utente autenticato sia la chiave.
  - La chiave serve a un monitor esterno. Per orchestratori e load balancer si usa `/health/live`: non tutti sanno inviare un'intestazione, e le sonde di Kubernetes la vogliono scritta in chiaro nel manifest (`httpHeaders` non legge dai Secret).

- Gli endpoint sono soggetti al rate limiting dell'applicazione, per esempio a quello di `AddDefaultRateLimiting`. Se le sonde condividono il limite con altro traffico possono ricevere `429`: in quel caso si separa la rete delle sonde oppure si aggiunge `DisableRateLimiting()` agli endpoint, meglio se raggiungibili solo dalla rete interna.

---

## Compatibilità

- **Framework:** .NET 10 (`net10.0`), ASP.NET Core 10.
- **Dipendenze:** `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore` 10.0.16, fissata in `Directory.Packages.props`.

---

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
