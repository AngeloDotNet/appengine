![AppEngine.EFCore.Repositories](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner-efcore-repositories.png)

# TinyAppEngine.EFCore.Repositories

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Repository generico **facoltativo** per Entity Framework Core, da usare insieme a [`TinyAppEngine.EFCore`](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.EFCore/README.md). Fa parte di [AppEngine](https://github.com/AngeloDotNet/appengine).

Il repository **non salva mai**: il salvataggio spetta al chiamante (`SaveChangesAsync` del `DbContext`) o alla unit of work.

## Funzionalità

- `IRepository<TEntity, TKey>`, registrato con `AddPersistence`;
- letture per chiave, elenco completo e conteggio;
- paginazione sempre ordinata, con l'elenco dei nomi di ordinamento ammessi;
- classe `Repository<TEntity, TKey, TDbContext>` estensibile per le query proprie.

## Installazione

Serve il **.NET 10 SDK**. Il pacchetto è sul feed privato BaGet: la configurazione di `nuget.config` è in [Installazione](https://github.com/AngeloDotNet/appengine/blob/main/docs/installazione.md).

```shell
dotnet add package TinyAppEngine.EFCore.Repositories
```

## Uso

```csharp
using AppEngine.EFCore.DependencyInjection;
using AppEngine.EFCore.Repositories.DependencyInjection;
using AppEngine.EFCore.Repositories.Interfaces;

builder.Services.AddPaging(); // facoltativo: pageSize massimo 100
builder.Services.AddPersistence<Product, Guid, AppDbContext>(sort => sort
    .Add("name", product => product.Name)          // il primo è l'ordinamento predefinito
    .Add("created", product => product.CreatedAt));

app.MapPost("/products", async (CreateProductDto dto, IRepository<Product, Guid> repository, AppDbContext db, CancellationToken ct) =>
{
    var product = new Product { Name = dto.Name };
    repository.Add(product);
    await db.SaveChangesAsync(ct);

    return Results.Created($"/products/{product.Id}", product.Id);
});

var page = await repository.GetPagedAsync(pageNumber: 1, pageSize: 20, sortBy: "name", descending: false, ct);
```

### Metodi

| Metodo di `IRepository<TEntity, TKey>` | Effetto |
|---|---|
| `GetByIdAsync`, `ExistsAsync` | Legge o verifica per chiave |
| `GetAllAsync`, `CountAsync` | Tutte le entità, o il loro numero |
| `GetPagedAsync(pageNumber, pageSize, sortBy, descending)` | Una pagina ordinata (`PaginatedList<TEntity>`) |
| `Add`, `AddRange`, `Update`, `UpdateRange`, `Delete`, `DeleteRange` | Registrano la modifica nel `DbContext`, senza salvare |
| `RemoveByIdAsync` | Cerca per chiave e segna per la cancellazione; `false` se non esiste |

Per aggiungere query proprie si deriva da `Repository<TEntity, TKey, TDbContext>`, che resta aperta all'estensione.

## Sicurezza

Il repository non applica autorizzazione, filtri per tenant o controlli di proprietà: vanno aggiunti dall'applicazione (rischio IDOR).

## Note e limiti

- **Ordinamento:** le pagine sono sempre ordinate. `sortBy` accetta solo i nomi registrati (senza distinzione tra maiuscole e minuscole); la chiave chiude l'ordinamento. Senza nomi registrati si ordina per chiave.
- **Errori:** `sortBy` sconosciuto produce `ArgumentException`; `pageNumber` o `pageSize` fuori limite `ArgumentOutOfRangeException`. L'applicazione decide come tradurli in risposta HTTP (di norma `400`).
- **Paginazione:** `pageNumber` parte da 1, sia nella chiamata sia nel risultato. Fino alla 2.x il risultato aveva `PageIndex`, da zero.
- **Cancellazione logica:** le letture includono i record cancellati, salvo `ApplySoftDeleteQueryFilter()` nel `DbContext`.

## Compatibilità

- **Framework:** .NET 10 (`net10.0`).
- **Dipendenze:** `Microsoft.EntityFrameworkCore`, con le versioni fissate in `Directory.Packages.props`.
- **Pacchetti AppEngine:** `TinyAppEngine.EFCore` e `TinyAppEngine.Results.Abstractions` (tipo `PaginatedList<T>`, namespace `AppEngine.Results`).

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
