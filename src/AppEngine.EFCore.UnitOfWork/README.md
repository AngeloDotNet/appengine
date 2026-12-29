![AppEngine.EFCore.UnitOfWork](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner-efcore-unitofwork.png)

# TinyAppEngine.EFCore.UnitOfWork

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Unit of work **facoltativa** e sottile sopra il `DbContext` di Entity Framework Core, con transazioni esplicite. Fa parte di [AppEngine](https://github.com/AngeloDotNet/appengine).

## Funzionalità

- `IUnitOfWork`, registrata con `AddUnitOfWork<TDbContext>`;
- un solo salvataggio per più modifiche;
- transazioni esplicite;
- `ExecuteInTransactionAsync`, compatibile con la riesecuzione automatica di EF Core.

## Installazione

Serve il **.NET 10 SDK**. Il pacchetto è sul feed privato BaGet: la configurazione di `nuget.config` è in [Installazione](https://github.com/AngeloDotNet/appengine/blob/main/docs/installazione.md).

```shell
dotnet add package TinyAppEngine.EFCore.UnitOfWork
```

## Uso

```csharp
using AppEngine.EFCore.UnitOfWork.DependencyInjection;
using AppEngine.EFCore.UnitOfWork.Interfaces;

builder.Services.AddUnitOfWork<AppDbContext>();

await unitOfWork.BeginTransactionAsync(ct);

repository.Add(order);                      // nessun salvataggio
await unitOfWork.SaveChangesAsync(ct);      // tutte le scritture in un colpo solo

await unitOfWork.CommitTransactionAsync(ct);
```

Con una strategia di riesecuzione (`EnableRetryOnFailure`) la transazione va aperta così:

```csharp
await unitOfWork.ExecuteInTransactionAsync(async token =>
{
    var order = new Order();                  // le entità si creano o si leggono qui dentro
    repository.Add(order);
    await unitOfWork.SaveChangesAsync(token);
}, ct);                                       // commit se va a buon fine, rollback se fallisce
```

### Metodi

| Metodo di `IUnitOfWork` | Effetto |
|---|---|
| `SaveChangesAsync` | Salva le modifiche e restituisce il numero di righe scritte |
| `ExecuteInTransactionAsync` | Esegue l'operazione in una transazione, compatibile con la riesecuzione |
| `BeginTransactionAsync` | Apre una transazione esplicita |
| `CommitTransactionAsync`, `RollbackTransactionAsync` | La confermano o la annullano |

## Note e limiti

- **Un solo contesto:** chiamare `AddUnitOfWork` per un secondo `DbContext` produce `InvalidOperationException`.
- **Transazione:** una `SaveChangesAsync` è già atomica. La transazione esplicita serve solo per più salvataggi.
- **Riesecuzione:** `BeginTransactionAsync` non è compatibile con `EnableRetryOnFailure`: serve `ExecuteInTransactionAsync`. Il change tracker viene svuotato a ogni nuovo tentativo e dopo il fallimento definitivo, quindi tutto il lavoro va fatto dentro l’operazione. Un commit riuscito ma segnalato come fallito viene ripetuto: l’operazione deve poterlo sopportare, per esempio con un vincolo unique.
- **Transazioni annidate:** `ExecuteInTransactionAsync` genera `InvalidOperationException` se una transazione è già aperta.
- **Commit o rollback falliti:** la transazione viene rilasciata, ma il change tracker può considerare salvate entità annullate: usa un contesto nuovo o `ChangeTracker.Clear()`.

## Compatibilità

- **Framework:** .NET 10 (`net10.0`).
- **Dipendenze:** `Microsoft.EntityFrameworkCore` e `Microsoft.EntityFrameworkCore.Relational`, con le versioni fissate in `Directory.Packages.props`. Il provider del database si aggiunge a parte.
- **Pacchetti AppEngine:** nessuno.

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
