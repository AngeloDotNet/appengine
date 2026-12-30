![AppEngine.Permissions](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner-permissions.png)

# TinyAppEngine.Permissions

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Permessi su tabelle dedicate del database, assegnati a ruoli e utenti. Fa parte di [AppEngine](https://github.com/AngeloDotNet/appengine).

Non è nel metapacchetto `TinyAppEngine`: si installa a parte.

> **Uno o più database.** I permessi possono stare in un solo database, con i tenant distinti dalla colonna tenant, oppure in un [database per tenant](#un-database-per-tenant).

## Funzionalità

- Permessi concessi ai ruoli e ai singoli utenti, con negazione esplicita che prevale sempre.
- Assegnazioni valide ovunque o in un solo tenant.
- `RequirePermission` su Minimal API, controller MVC e hub SignalR.
- Servizio di amministrazione ed endpoint pronti, protetti da un permesso.
- Cache in memoria con FusionCache, aggiornata a ogni modifica fatta dal servizio.

## Installazione

Serve il **.NET 10 SDK**. Il pacchetto è sul feed privato BaGet: la configurazione di `nuget.config` è in [Installazione](https://github.com/AngeloDotNet/appengine/blob/main/docs/installazione.md).

```shell
dotnet add package TinyAppEngine.Permissions
```

## Uso

Le tabelle entrano nel `DbContext` dell'applicazione, che poi crea la migrazione.

```csharp
using AppEngine.Permissions;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.AddPermissions();
    }
}
```

Nomi delle tabelle e schema si possono cambiare:

```csharp
modelBuilder.AddPermissions(options =>
{
    options.Schema = "security";
    options.UserPermissionsTable = "AclUsers";
});
```

### Modello

| Tabella | Contenuto | Chiave |
|---|---|---|
| `Permissions` | codice del permesso (es. `orders.delete`) e descrizione | codice |
| `RolePermissions` | permessi concessi a un ruolo | ruolo, codice, tenant |
| `UserPermissions` | permessi concessi o negati a un utente | utente, codice, tenant |

Il tenant vuoto (`PermissionTenant.Any`) indica un'assegnazione valida in tutti i tenant. Eliminando un permesso si eliminano le sue assegnazioni.

Le classi corrispondenti sono `PermissionDefinition`, `RoleAssignment` e `UserAssignment`.

Lunghezze massime: 128 caratteri per codice, ruolo e utente, 64 per il tenant, 512 per la descrizione.

### Calcolo dei permessi

```csharp
using AppEngine.Permissions.DependencyInjection;

builder.Services.AddEnginePermissions<AppDbContext>(builder.Configuration);
```

```json
{
  "Caching": {
    "Permissions": {
      "CacheKeyPrefix": "myapp:permissions:",
      "DefaultEntryOptions": { "Duration": "00:05:00" }
    }
  },
  "Permissions": {
    "UserIdClaimType": "sub",
    "TenantClaimType": "tenant_id"
  }
}
```

La sezione `Permissions` è facoltativa: quelli mostrati sono i valori predefiniti. Prefisso e durata della cache sono obbligatori e controllati all'avvio.

ASP.NET Core rinomina alcuni claim leggendo il token (`MapInboundClaims`, attivo di default). Se `TenantClaimType` è `tid`, `idp`, `group` o `groupsid`, il tenant si legge anche dal nome rinominato; se i due hanno valori diversi l'accesso è negato. Per ogni altro claim va indicato il nome così come compare nell'utente.

```csharp
using AppEngine.Permissions.Interfaces;

app.MapDelete("/orders/{id}", async (int id, ClaimsPrincipal user, IPermissionService permissions) =>
    await permissions.HasPermissionAsync(user, "orders.delete") ? Results.NoContent() : Results.Forbid())
    .RequireAuthorization();
```

### Protezione degli endpoint

Su endpoint e gruppi delle Minimal API:

```csharp
using AppEngine.Permissions.Endpoints;

app.MapDelete("/orders/{id}", (int id) => Results.NoContent()).RequirePermission("orders.delete");

app.MapGroup("/reports").RequirePermission("reports.read");
```

Sui controller MVC, su classe o azione:

```csharp
using AppEngine.Permissions.Authorization;

[ApiController]
[Route("orders")]
[RequirePermission("orders.read")]
public sealed class OrdersController : ControllerBase
{
    [HttpDelete("{id}")]
    [RequirePermission("orders.delete")] // richiede entrambi i permessi
    public IActionResult Delete(int id) => NoContent();
}
```

Sugli hub SignalR, sulla classe o sul singolo metodo:

```csharp
using AppEngine.Permissions.Authorization;

public sealed class OrdersHub : Hub
{
    [RequirePermission("orders.delete")]
    public Task Delete(int id) => Task.CompletedTask;
}
```

Sulla classe il controllo avviene alla connessione; sul metodo a ogni chiamata, e il rifiuto arriva al client come `HubException` con la chiave `ERROR_PERMISSION_DENIED`.

Sulle pagine e sui componenti Blazor l'attributo non è supportato: non va usato per proteggerli.

- Senza autenticazione la risposta è `401`, senza il permesso `403`.
- Più permessi richiesti sullo stesso endpoint servono tutti.
- Si applica anche la policy di autorizzazione predefinita, e le policy dell'applicazione restano invariate. `AllowAnonymous` apre l'endpoint anche se richiede un permesso.
- L'applicazione configura l'autenticazione (per esempio con `TinyAppEngine.Auth`); `AddEnginePermissions` registra già l'autorizzazione.

### Amministrazione

`IPermissionAdminService`, registrato da `AddEnginePermissions`, gestisce permessi e assegnazioni.

| Operazione | Metodi |
|---|---|
| Permessi | `GetPermissionsAsync`, `CreatePermissionAsync`, `UpdatePermissionAsync`, `DeletePermissionAsync` |
| Ruoli | `GetRolePermissionsAsync`, `GrantToRoleAsync`, `RevokeFromRoleAsync` |
| Utenti | `GetUserPermissionsAsync`, `GrantToUserAsync`, `DenyToUserAsync`, `RemoveFromUserAsync` |

Il package non concede nulla da solo: il primo amministratore si assegna nel codice di avvio, dopo le migrazioni. Ripetere l'esecuzione non dà problemi.

```csharp
using AppEngine.Permissions.Interfaces;

await using var scope = app.Services.CreateAsyncScope();
var permissions = scope.ServiceProvider.GetRequiredService<IPermissionAdminService>();

await permissions.CreatePermissionAsync("orders.delete", "Elimina gli ordini"); // Conflict se esiste già
var result = await permissions.GrantToRoleAsync("admin", "orders.delete");
if (!result.Success)
{
    throw new InvalidOperationException("Cannot assign the first administrator.");
}
```

- **Nessun controllo di accesso:** va protetto ciò che espone queste operazioni.
- **Salvataggio immediato:** ogni operazione usa una propria istanza del `DbContext`, salva e invalida la cache. Non salva le modifiche in sospeso del chiamante e non può entrare in una sua transazione.
- **Codici:** fino a 128 lettere senza accenti, cifre e `. - _ :`, con almeno una lettera o una cifra. Descrizione fino a 512 caratteri.
- **Tenant:** `null` significa tutti i tenant; una stringa vuota è rifiutata.
- **Confronto esatto:** un codice scritto con maiuscole diverse è "non trovato"; un ruolo o un utente che sul database differisce solo per le maiuscole dà "conflitto".
- **Elenchi:** paginati, da 1 a 100 elementi, con `PaginatedList<T>` (`PageIndex` da zero).
- **Esiti:** `Result` di `OperationResults`: non trovato, conflitto, oppure errori di validazione con le chiavi di `PermissionErrorKeys`.

### Endpoint di amministrazione

Facoltativi: si attivano con una riga, scegliendo l'indirizzo base e il permesso che li protegge tutti.

```csharp
using AppEngine.Permissions.Endpoints;

app.MapPermissionAdminEndpoints("/api/v1/permissions", "permissions.manage");
```

| Metodo e percorso | Cosa fa | Dati |
|---|---|---|
| `GET /definitions` | elenca i permessi | `pageNumber`, `pageSize` |
| `POST /definitions` | crea un permesso | corpo `code`, `description` |
| `PUT /definitions/{code}` | cambia la descrizione | corpo `description` |
| `DELETE /definitions/{code}` | elimina il permesso e le assegnazioni | |
| `GET /roles` | assegnazioni di un ruolo | `roleName`, `pageNumber`, `pageSize` |
| `PUT /roles` | concede a un ruolo | corpo `roleName`, `permissionCode`, `tenantId` |
| `DELETE /roles` | revoca da un ruolo | `roleName`, `permissionCode`, `tenantId` |
| `GET /users` | concessioni e negazioni di un utente | `userId`, `pageNumber`, `pageSize` |
| `PUT /users` | concede o nega a un utente | corpo `userId`, `permissionCode`, `tenantId`, `isGranted` (obbligatorio) |
| `DELETE /users` | rimuove l'assegnazione | `userId`, `permissionCode`, `tenantId` |

Ruoli e utenti viaggiano in query o nel corpo, mai nel percorso. Gli errori sono `ProblemDetails` con chiavi di traduzione: `401`, `403`, `404`, `409`, `422` per i valori non validi, `400` per una richiesta malformata.

#### Chi può fare cosa

- Tutti gli endpoint richiedono il permesso indicato, che l'applicazione crea e assegna nel codice di avvio.
- **Chiamante senza tenant:** gestisce tutto.
- **Chiamante con un tenant:** legge e cambia solo le assegnazioni di quel tenant (`tenantId` va indicato ed è il suo) e consulta i permessi senza modificarli. Nel proprio tenant può concedere **qualsiasi** permesso, anche quello di amministrazione: se un permesso deve restare ai soli amministratori globali, non va creato un amministratore di tenant.
- Il permesso che protegge gli endpoint non si può eliminare da qui.
- Il limite per tenant vale per questi endpoint, non per `IPermissionAdminService`: chi lo espone in altro modo deve applicarlo.

### Un database per tenant

La connessione si sceglie quando si configura il `DbContext`, con uno stato della richiesta:

```csharp
builder.Services.AddDbContext<AppDbContext>((services, options) => options
    .UseNpgsql(services.GetRequiredService<ITenantConnection>().ConnectionString));
```

`ITenantConnection` è un servizio dell'applicazione.

- **Lettura e amministrazione** lavorano sul database della richiesta. Ogni database ha le proprie tabelle, con permessi e assegnazioni propri; le migrazioni vanno applicate a tutti.
- **Amministrare un altro tenant** significa puntare la richiesta al suo database: il pacchetto non sceglie database per conto dell'applicazione. Il controllo su chi può farlo è dell'applicazione.
- **Connessione cambiata sul contesto** (per esempio con `SetConnectionString` in un middleware): l'amministrazione non la può ricostruire e genera `InvalidOperationException`, senza scrivere nulla.
- **SQL Server:** la stringa di connessione deve indicare il database (`Initial Catalog` o `Database`), anche con un solo database; senza, i controlli dei permessi e l'amministrazione generano `InvalidOperationException`. Con una propria `IPermissionDatabaseKey` la regola la decide l'implementazione.
- **Cache:** le voci sono separate per server e database della connessione. Se due tenant condividono entrambi (uno schema per tenant, o un database scelto in altro modo) va registrata un'implementazione di `IPermissionDatabaseKey` che li distingua, altrimenti si leggono i permessi l'uno dell'altro.
- **Registrazione del contesto:** un database per tenant richiede `AddDbContext`. Con una factory o con il pool l'amministrazione prende il contesto da uno scope nuovo: se lì il database non è quello della richiesta, genera `InvalidOperationException`.
- **Schema per tenant con factory o pool:** lo scope nuovo non conosce il tenant della richiesta. Va registrata una `IPermissionDatabaseKey` che distingua gli schemi, così l'amministrazione si ferma invece di scrivere nello schema senza tenant.
- **Connessione condivisa nella richiesta** (una `DbConnection` registrata come servizio): l'amministrazione non la riusa, per non entrare nella transazione di chi chiama, e prende il contesto da uno scope nuovo.
- **Connessione scelta all'apertura** (per esempio con un interceptor `ConnectionOpening`): la chiave si calcola a connessione chiusa e non distingue i database. Serve un'implementazione di `IPermissionDatabaseKey` basata sul tenant.
- **Cache condivisa** (L2 o backplane) tra più applicazioni: se raggiungono lo stesso database con nomi di server diversi, le revoche non si propagano. Va registrata in tutte la stessa `IPermissionDatabaseKey`.
- Fuori da una richiesta (job, seeding) la scelta del database va fatta nello scope da cui si risolvono i servizi.

### Regole del calcolo

- Senza un'assegnazione che lo concede, un permesso è negato. La negazione all'utente prevale su ogni concessione.
- Un'assegnazione senza tenant vale ovunque; una con tenant solo in quel tenant.
- I ruoli si leggono dal `RoleClaimType` delle identità autenticate, lo stesso di `RequireRole`.
- Ruoli, codici e identificativi distinguono maiuscole e minuscole su ogni database.
- L'utente si legge da `UserIdClaimType`. Solo con il valore predefinito `sub`, se il claim manca si legge `ClaimTypes.NameIdentifier`, il nome con cui ASP.NET Core lo rinomina.
- **Nessun permesso** se l'utente non è identificato, o se il claim di utente o tenant è ripetuto con valori diversi o non è valido (vuoto, con caratteri di controllo, più lungo di 128 caratteri per l'utente o 64 per il tenant).
- Il tenant si può leggere da altrove registrando un'implementazione di `IPermissionTenantReader`.

#### Cache

Le assegnazioni di ogni ruolo e di ogni utente stanno nella cache FusionCache `Permissions` di [TinyAppEngine.Caching](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Caching/README.md): una modifica fatta con il servizio di amministrazione vale subito, una fatta direttamente sul database alla scadenza. Con più istanze si aggiunge Redis sul builder restituito (`.WithEngineRedis(builder.Configuration)` di `TinyAppEngine.Caching.Redis`). Attivando `IsFailSafeEnabled`, con il database non raggiungibile si riusano assegnazioni scadute, comprese quelle revocate. `EagerRefreshThreshold` viene ignorato, perché la lettura non può continuare in background.

## Compatibilità

- **Framework:** .NET 10 (`net10.0`), con il framework ASP.NET Core.
- **Dipendenze:** `Microsoft.EntityFrameworkCore` e `Microsoft.EntityFrameworkCore.Relational` 10.0.16, `OperationResultTools` 1.0.39. Il motore del database lo sceglie l'applicazione.
- **Pacchetti AppEngine:** `TinyAppEngine.Caching` e `TinyAppEngine.Results`.

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
