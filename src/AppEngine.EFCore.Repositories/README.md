![AppEngine.EFCore.Repositories](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner-efcore-repositories.png)

# TinyAppEngine.EFCore.Repositories

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Repository generico **facoltativo** per Entity Framework Core, da usare insieme a [`TinyAppEngine.EFCore`](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.EFCore/README.md). Fa parte di [AppEngine](https://github.com/AngeloDotNet/appengine).

Il repository **non salva mai**: il salvataggio spetta al chiamante (`SaveChangesAsync` del `DbContext`) o alla unit of work.

## Installazione

Serve il **.NET 10 SDK**. Il pacchetto è sul feed privato BaGet: la configurazione di `nuget.config` è nel [README principale](https://github.com/AngeloDotNet/appengine#installazione).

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

## Da sapere

- **Ordinamento:** le pagine sono sempre ordinate. `sortBy` accetta solo i nomi registrati (senza distinzione tra maiuscole e minuscole); la chiave chiude l'ordinamento. Senza nomi registrati si ordina per chiave.
- **Errori:** `sortBy` sconosciuto produce `ArgumentException`; `pageNumber` o `pageSize` fuori limite `ArgumentOutOfRangeException`. L'applicazione decide come tradurli in risposta HTTP (di norma `400`).
- **Paginazione:** `pageNumber` parte da 1, `PageIndex` nel risultato da 0.
- **Cancellazione logica:** le letture includono i record cancellati, salvo `ApplySoftDeleteQueryFilter()` nel `DbContext`.

## Sicurezza

Il repository non applica autorizzazione, filtri per tenant o controlli di proprietà: vanno aggiunti dall'applicazione (rischio IDOR).

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
