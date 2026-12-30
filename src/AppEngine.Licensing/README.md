![AppEngine.Licensing](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner-licensing.png)

# TinyAppEngine.Licensing

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Licenze per aziende e singoli utenti: piani con funzioni e quote di consumo, validità e posti. Fa parte di [AppEngine](https://github.com/AngeloDotNet/appengine).

Non è nel metapacchetto `TinyAppEngine`: si installa a parte.

> Serve a regolare che cosa può usare chi ha sottoscritto un piano. **Non protegge il software dalla copia:** chi controlla il database può cambiare le licenze.

## Funzionalità

- Piani con funzioni incluse e quote di consumo (per giorno, per mese o senza azzeramento).
- Licenza di un'azienda (tenant), con un numero di posti da assegnare agli utenti, o di un singolo utente.
- Validità con inizio e fine.
- Quota condivisa dall'azienda, con un tetto facoltativo per ciascun utente.
- `RequireFeature` e `ConsumeQuota` sugli endpoint; servizi per leggere, consumare e amministrare.

## Installazione

Serve il **.NET 10 SDK**. Il pacchetto è sul feed privato BaGet: la configurazione di `nuget.config` è in [Installazione](https://github.com/AngeloDotNet/appengine/blob/main/docs/installazione.md).

```shell
dotnet add package TinyAppEngine.Licensing
```

## Uso

Le tabelle entrano nel `DbContext` dell'applicazione, che poi crea la migrazione.

```csharp
using AppEngine.Licensing;
using AppEngine.Licensing.DependencyInjection;
using AppEngine.Licensing.Endpoints;

builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddEngineLicensing<AppDbContext>(builder.Configuration); // dopo l'autenticazione dell'applicazione

var app = builder.Build();

app.MapGet("/export", Export).RequireFeature("export");
app.MapPost("/reports", CreateReport).ConsumeQuota("reports");

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.AddLicensing(); // facoltativo: lo schema delle tabelle
}
```

Sui controller si usa `[RequireFeature("export")]`.

Sugli hub SignalR l'attributo va sulla classe o sul singolo metodo. Sulla classe il controllo avviene alla connessione; sul metodo a ogni chiamata, e il rifiuto arriva al client come `HubException` con la chiave `ERROR_FEATURE_NOT_INCLUDED`.

Sulle pagine e sui componenti Blazor l'attributo non è supportato: non va usato per proteggerli.

### Piani e licenze

`ILicenseAdminService` crea piani e licenze e assegna i posti. **Non controlla chi lo chiama:** gli endpoint che lo espongono vanno protetti dall'applicazione.

```csharp
await admin.SavePlanAsync("pro", ["export"],
    [new PlanQuotaRequest("reports", Limit: 1000, QuotaPeriod.Month, UserLimit: 100)]);

var license = await admin.CreateOrganizationLicenseAsync("pro", tenantId: "acme", seats: 5,
    validFrom: DateTimeOffset.UtcNow, validTo: DateTimeOffset.UtcNow.AddYears(1));

await admin.AssignSeatAsync(license.Content, userId);
```

`SavePlanAsync` sostituisce funzioni e quote del piano, con effetto immediato sulle licenze esistenti. Un piano in uso non si elimina; eliminando una licenza si eliminano posti e consumi.

### Chi può usare cosa

- L'utente è il claim `sub` (o il name identifier), l'azienda il claim `tenant_id`. Si cambiano nella sezione `Licensing` (`UserIdClaimType`, `TenantClaimType`) o registrando un `ILicenseTenantReader`.
- La licenza di un'azienda vale solo per chi ha un **posto** assegnato; quella di un utente vale da sola.
- Con più licenze valide, le funzioni si sommano.
- **Nessuna funzione** se l'utente non è identificato, o se il claim di utente o azienda è ripetuto con valori diversi o non è valido.
- Le licenze si leggono dal database a ogni richiesta, senza cache: una revoca ha effetto subito.

### Quote

- Si addebita la licenza dell'azienda che comprende la quota (con un posto), altrimenti quella dell'utente; tra più licenze quella iniziata più di recente. Esaurita quella, **non si passa a un'altra**.
- Il limite vale per la licenza; `UserLimit` limita ciascun utente dentro la licenza di un'azienda. Totale e tetto si aggiornano insieme, con aggiornamenti condizionati nel database: richieste contemporanee non li superano.
- I periodi sono in UTC. Una licenza nuova parte con i contatori a zero.
- `ConsumeQuota` scala 1 prima dell'endpoint e lo restituisce se la richiesta fallisce (eccezione o stato 400 e oltre). Senza unità risponde `429` (`ERROR_QUOTA_EXCEEDED`), senza licenza che la comprenda `403` (`ERROR_QUOTA_NOT_INCLUDED`).
- Dal codice si usa `IQuotaService`, per quantità diverse da 1:

```csharp
var result = await quotas.ConsumeAsync(user, "reports", amount: 10);

if (result.Status == QuotaStatus.Granted)
{
    // se l'operazione fallisce: await quotas.RefundAsync(result.Receipt!);
}
```

Il consumo è salvato subito, in una transazione propria e su un `DbContext` distinto da quello della richiesta. `RefundAsync` va chiamato una sola volta per ricevuta.

### Con permessi e più database

- Per richiedere permesso **e** licenza si sommano i due controlli: `.RequirePermission("reports.create").RequireFeature("reports")` (con [`TinyAppEngine.Permissions`](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Permissions/README.md)).
- Con SQL Server la stringa di connessione deve indicare il database (`Initial Catalog` o `Database`); senza, le operazioni di licenza generano `InvalidOperationException`.
- Con un database per tenant si lavora sul database della richiesta, scelto quando si configura il `DbContext`.

## Sicurezza

- `ILicenseAdminService` e `IQuotaService.RefundAsync` sono per il codice del server: non vanno esposti senza autorizzazione.
- Il claim dell'azienda deve venire da un token verificato dal server.
- Gli identificativi degli utenti salvati con i posti e i consumi sono dati personali: vanno cancellati secondo le regole del progetto.

## Note e limiti

- Serve un provider relazionale di EF Core; la concorrenza è stata provata su PostgreSQL e SQLite, non su SQL Server.
- Non ci sono endpoint di amministrazione.
- `ILicenseAdminService` restituisce `Result` (namespace `AppEngine.Results`): `Validation` con gli errori per campo, `NotFound` o `Conflict`. Con [`TinyAppEngine.Results`](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Results/README.md) diventano 422, 404 e 409.
- `ConsumeQuota` è un filtro delle minimal API: sui controller MVC si usa `IQuotaService`.
- Se il processo si ferma durante la richiesta, l'unità scalata non viene restituita.

## Compatibilità

- **Framework:** .NET 10 (`net10.0`), con il framework ASP.NET Core.
- **Dipendenze:** `Microsoft.EntityFrameworkCore` e `Microsoft.EntityFrameworkCore.Relational` 10.0.16. Il motore del database lo sceglie l'applicazione.
- **Pacchetti AppEngine:** `TinyAppEngine.Results.Abstractions`.

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
