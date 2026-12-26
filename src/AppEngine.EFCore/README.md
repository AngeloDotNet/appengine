![AppEngine.EFCore](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner-efcore.png)

# TinyAppEngine.EFCore

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Componenti per l'accesso ai dati con Entity Framework Core nelle Web API ASP.NET Core. Fa parte di [AppEngine](https://github.com/AngeloDotNet/appengine).

## Funzionalità

- Entità base: `BaseEntity<TKey>`, `BaseAuditable<TKey>`, `BaseSoftDelete<TKey>`.
- Interceptor per l'auditing (chi e quando) e per la cancellazione logica.
- Repository generico, con risultati paginati (`PaginatedList<T>` di `OperationResultTools`), e unit of work opzionale.
- Endpoint CRUD generici per minimal API, con validazione FluentValidation.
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
using AppEngine.EFCore.Interceptors;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();
builder.Services.AddAuthentication().AddBearerToken(); // o il proprio schema
builder.Services.AddAuthorization();

builder.Services.AddInterceptors();
builder.Services.AddDbContext<AppDbContext>((services, options) => options
    .UseSqlite(builder.Configuration.GetConnectionString("Default"))
    .AddInterceptors(
        services.GetRequiredService<AuditSaveChangesInterceptor>(),
        services.GetRequiredService<SoftDeleteInterceptor>()));

builder.Services.AddPersistence<Product, Guid, AppDbContext>(); // AddPersistenceUoW registra anche IUnitOfWork
builder.Services.AddScoped<IValidator<CreateProductDto>, CreateProductValidator>();
builder.Services.AddScoped<IValidator<UpdateProductDto>, UpdateProductValidator>();

var app = builder.Build();

app.MapCrudEndpoints<Product, Guid, ProductDto, CreateProductDto, UpdateProductDto>(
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
        => modelBuilder.Entity<Product>().HasQueryFilter(product => !product.IsDeleted);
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
- **Cancellazione logica:** la libreria imposta `IsDeleted`, ma non filtra le letture. Il filtro globale (`HasQueryFilter`) va dichiarato nel `DbContext`, come nell'esempio.
- **Interceptor:** agiscono su `SaveChangesAsync`, non su `SaveChanges` sincrono.
- **Salvataggio:** i metodi asincroni del repository (`AddAsync`, `UpdateAsync`, `DeleteAsync`, ecc.) salvano subito; quelli sincroni no.
- **Paginazione:** `GetPagedAsync` riceve `pageNumber` da 1, ma `PageIndex` nel risultato parte da 0. Non impone un massimo a `pageSize` e l'endpoint CRUD di elenco restituisce tutti i record. Con molti dati conviene un endpoint dedicato e limitato.
- **Errori di validazione:** la risposta è `422` in formato ProblemDetails.

## Compatibilità

- **Framework:** .NET 10 (`net10.0`), ASP.NET Core 10.
- **Dipendenze:** `Microsoft.EntityFrameworkCore` e `Microsoft.EntityFrameworkCore.Relational` 10.0.16 (EF Core 10), `FluentValidation` 12.2.0, `OperationResultTools` 1.0.39. Versioni fissate in `Directory.Packages.props`.
- **Provider:** va scelto compatibile con EF Core 10.
- **Pacchetti AppEngine:** nessuno.

## Sicurezza

- Gli endpoint CRUD non impongono autorizzazione né controlli di proprietà. Senza di essi un utente può leggere o modificare le risorse di un altro (IDOR): vanno aggiunti per ogni risorsa.
- La cancellazione logica nasconde i dati solo se il filtro globale è dichiarato nel `DbContext`.
- I dati di auditing (chi ha modificato e quando) sono dati personali: vanno conservati e cancellati secondo le regole del progetto.
- La stringa di connessione spesso contiene credenziali: va in User Secrets o in variabili d'ambiente, mai nel repository.

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
