![AppEngine.EFCore](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner-efcore.png)

# TinyAppEngine.EFCore

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Componenti per l'accesso ai dati con Entity Framework Core nelle Web API ASP.NET Core. Fa parte di [AppEngine](https://github.com/AngeloDotNet/appengine).

## Funzionalità

- Entità base: `BaseEntity<TKey>`, `BaseAuditable<TKey>`, `BaseSoftDelete<TKey>`.
- Interceptor per l'auditing (chi e quando) e per la cancellazione logica, con `TimeProvider`.
- `ApplySoftDeleteQueryFilter()` per nascondere i record cancellati in tutte le query (facoltativo).
- Repository e unit of work sono in pacchetti facoltativi: [`TinyAppEngine.EFCore.Repositories`](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.EFCore.Repositories/README.md) e [`TinyAppEngine.EFCore.UnitOfWork`](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.EFCore.UnitOfWork/README.md).
- Endpoint CRUD generici per minimal API, direttamente sul `DbContext`, con elenco paginato e validazione FluentValidation.
- Filtri `IQueryable`: `WhereActive()` esclude i record cancellati logicamente, `ForTenant(tenantId)` tiene quelli di un tenant (`ITenantEntity<TTenantId>`).
- `ApplyMigrations<TDbContext>()` per applicare le migrazioni all'avvio.

## Installazione

Serve il **.NET 10 SDK**. Il pacchetto è sul feed privato BaGet: la configurazione di `nuget.config` è nel [README principale](https://github.com/AngeloDotNet/appengine#installazione).

```shell
dotnet add package TinyAppEngine.EFCore
```

Il provider del database (SQL Server, PostgreSQL, SQLite, ecc.) si aggiunge a parte.

## Uso

```csharp
using AppEngine.EFCore.DependencyInjection;
using AppEngine.EFCore.Endpoints;
using AppEngine.EFCore.Entities;
using AppEngine.EFCore.Filtering;
using AppEngine.EFCore.Interceptors;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddAuthentication().AddBearerToken(); // o il proprio schema
builder.Services.AddAuthorization();

builder.Services.AddInterceptors();
builder.Services.AddDbContext<AppDbContext>((services, options) => options
    .UseSqlite(builder.Configuration.GetConnectionString("Default"))
    .AddInterceptors(
        services.GetRequiredService<AuditSaveChangesInterceptor>(),
        services.GetRequiredService<SoftDeleteInterceptor>()));

builder.Services.AddPaging(options => options.MaxPageSize = 100); // facoltativo: questi sono i valori predefiniti
builder.Services.AddScoped<IValidator<CreateProductDto>, CreateProductValidator>();
builder.Services.AddScoped<IValidator<UpdateProductDto>, UpdateProductValidator>();

var app = builder.Build();

app.MapCrudEndpoints<Product, Guid, ProductDto, CreateProductDto, UpdateProductDto, AppDbContext>(
        routePrefix: "/api/products",
        tags: "Products",
        validationGroupName: "Products",
        idSelector: product => product.Id,
        toReadDto: product => new ProductDto(product.Id, product.Name),
        toEntityFromCreate: dto => new Product { Name = dto.Name },
        applyUpdate: (product, dto) => product.Name = dto.Name)
    .RequireAuthorization();

app.Run();

public sealed class Product : BaseSoftDelete<Guid>
{
    public string Name { get; set; } = string.Empty;
}

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.ApplySoftDeleteQueryFilter(); // dopo aver configurato le entità
}

public sealed record ProductDto(Guid Id, string Name);
public sealed record CreateProductDto(string Name);
public sealed record UpdateProductDto(string Name);

public sealed class CreateProductValidator : AbstractValidator<CreateProductDto>
{
    public CreateProductValidator() => RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
}

public sealed class UpdateProductValidator : AbstractValidator<UpdateProductDto>
{
    public UpdateProductValidator() => RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
}
```

## Da sapere

- **Autorizzazione:** gli endpoint CRUD non la impongono. Va aggiunta sul gruppo restituito (`RequireAuthorization()`), insieme ai controlli di proprietà sui dati.
- **Cancellazione logica:** gli endpoint CRUD non restituiscono, modificano o cancellano mai un record già cancellato (`404`). Le altre query sono filtrate solo con `ApplySoftDeleteQueryFilter()` nel `DbContext` (filtro con nome `SoftDelete`, escludibile con `IgnoreQueryFilters`) o con `WhereActive()`. Un'entità con un filtro senza nome non può ricevere anche quello con nome: in quel caso si dichiarano entrambi con un nome.
- **Tenant:** la libreria non determina il tenant corrente e gli endpoint CRUD non filtrano per tenant. `ForTenant` riceve un identificativo preso da una fonte fidata (per esempio un claim), mai da un valore scelto dal client.
- **Interceptor:** agiscono su `SaveChanges` e `SaveChangesAsync`, in qualsiasi ordine di registrazione. La cancellazione logica valorizza `Deleted*` e `Updated*` con lo stesso istante.
- **Utente corrente:** `AddInterceptors` registra ciò che serve a leggere l’utente dalla richiesta HTTP; un `ICurrentUserService` già registrato dall’applicazione resta quello in uso.
- **Risposta alla creazione:** `Location` segue il percorso della richiesta, quindi comprende `PathBase` e i gruppi di route che contengono il CRUD; la chiave è codificata.
- **Chiave:** serve una chiave singola del tipo `TKey`; le chiavi composte non sono supportate. Altrimenti `MapCrudEndpoints` ferma l’avvio con un errore. Per questo controllo il `DbContext` viene risolto mentre si mappano le rotte, quindi deve potersi creare fuori da una richiesta HTTP.
- **Concorrenza:** se il modello dichiara un token (`IsRowVersion()` o `IsConcurrencyToken()`), `GET /{id}`, `POST` e `PUT` restituiscono `ETag`. `PUT` e `DELETE` rispondono `412` se `If-Match` non corrisponde e `409` se il record cambia mentre viene salvato. Senza `If-Match` la versione letta dal client non viene controllata. Un token non generato dal database va cambiato dall’applicazione a ogni modifica, altrimenti `ETag` non cambia; senza token un `If-Match` diverso da `*` riceve `412`. Contano solo i token dichiarati sull’entità: quelli di tipi owned o complex non producono `ETag`.
- **Conflitti fuori dal CRUD:** `AddConcurrencyExceptionHandler()` trasforma `DbUpdateConcurrencyException` in `409`. Va chiamato prima di registrare un gestore generico, come quello di `TinyAppEngine.Errors`, e serve `UseExceptionHandler()`.
- **Dati collegati:** la cancellazione logica di un padre conserva i tipi owned, i figli delle relazioni obbligatorie (anche molti a molti) e le chiavi esterne di quelle opzionali; i figli `ISoftDelete` caricati nel `DbContext` sono cancellati logicamente, quelli non caricati restano invariati. Un figlio non `ISoftDelete` rimosso o scollegato nello stesso salvataggio del padre resta com'era: va salvato prima, con una chiamata a parte. `ExecuteUpdate` ed `ExecuteDelete` non passano dagli interceptor.
- **Paginazione:** l'elenco CRUD è `GET /?pageNumber=1&pageSize=20`, ordinato per chiave, e risponde con `PaginatedList<T>`: `pageNumber` parte da 1, `pageIndex` nel risultato da 0. Il `pageSize` massimo è 100 (configurabile con `AddPaging`); valori fuori limite ricevono `400`.
- **Errori di validazione:** gli endpoint CRUD validano con il filtro di `TinyAppEngine.Validations`: risposta `422` in formato ProblemDetails, titolo `ERROR_VALIDATION` ed `errors` raggruppati per campo. `ConfigureValidation` cambia formato e titolo.

## Compatibilità

- **Framework:** .NET 10 (`net10.0`), ASP.NET Core 10.
- **Dipendenze:** `Microsoft.EntityFrameworkCore` e `Microsoft.EntityFrameworkCore.Relational` 10.0.16 (EF Core 10), `OperationResultTools` 1.0.39. `FluentValidation` 12.2.0 arriva da `TinyAppEngine.Validations`. Versioni fissate in `Directory.Packages.props`.
- **Provider:** va scelto compatibile con EF Core 10.
- **Pacchetti AppEngine:** `TinyAppEngine.Validations`.

## Sicurezza

- Gli endpoint CRUD non impongono autorizzazione né controlli di proprietà. Senza di essi un utente può leggere o modificare le risorse di un altro (IDOR): vanno aggiunti per ogni risorsa.
- Fuori dagli endpoint CRUD, la cancellazione logica nasconde i dati solo se il filtro è dichiarato nel `DbContext`.
- I dati di auditing (chi ha modificato e quando) sono dati personali: vanno conservati e cancellati secondo le regole del progetto.
- La stringa di connessione spesso contiene credenziali: va in User Secrets o in variabili d'ambiente, mai nel repository.

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
