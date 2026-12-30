# Concorrenza ottimistica e pessimistica

[← README di TinyAppEngine.EFCore](../src/AppEngine.EFCore/README.md)

Due modi per non perdere modifiche quando più richieste toccano la stessa riga:

| | Ottimistica | Pessimistica |
|---|---|---|
| Come funziona | Al salvataggio si controlla che la riga non sia cambiata | La riga è bloccata da quando si legge |
| Quando usarla | I conflitti sono rari | La stessa riga è modificata spesso e ripetere l'operazione costa |
| In caso di conflitto | Errore: `412` o `409` | La seconda richiesta aspetta |
| Database | Tutti quelli con un token di concorrenza in EF Core | SQL Server e PostgreSQL |

## Concorrenza ottimistica

- **Token:** se il modello dichiara un token (`IsRowVersion()` o `IsConcurrencyToken()`), `GET /{id}`, `POST` e `PUT` restituiscono `ETag`. `PUT` e `DELETE` rispondono `412` se `If-Match` non corrisponde e `409` se il record cambia mentre viene salvato. Senza `If-Match` la versione letta dal client non viene controllata. Un token non generato dal database va cambiato dall’applicazione a ogni modifica, altrimenti `ETag` non cambia; senza token un `If-Match` diverso da `*` riceve `412`. Contano solo i token dichiarati sull’entità: quelli di tipi owned o complex non producono `ETag`.
- **Conflitti fuori dal CRUD:** `AddConcurrencyExceptionHandler()` trasforma `DbUpdateConcurrencyException` in `409`. Va chiamato prima di registrare un gestore generico, come quello di `TinyAppEngine.Errors`, e serve `UseExceptionHandler()`.
- **Multi-tenancy:** `TenantId` è un token di concorrenza ma non entra nell'`ETag`: vedi [Multi-tenancy](../src/AppEngine.EFCore/README.md#multi-tenancy).

## Concorrenza pessimistica: blocco di una riga

Quando la stessa riga è modificata spesso e ripetere l'operazione costa (scorte, saldi, posti), si può bloccarla in lettura: chi chiede la stessa riga aspetta la fine della transazione.

```csharp
using AppEngine.EFCore.Locking;

await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

var product = await db.FindForUpdateAsync<Product>(id, cancellationToken);
if (product is null || product.Stock < quantity)
{
    return false;
}

product.Stock -= quantity;
await db.SaveChangesAsync(cancellationToken);
await transaction.CommitAsync(cancellationToken);
```

- **Solo SQL Server** (`UPDLOCK, ROWLOCK`) **e PostgreSQL** (`FOR UPDATE`); con altri provider genera `NotSupportedException`. Il comportamento è stato provato su PostgreSQL 19; su SQL Server è verificato solo il SQL generato.
- **Transazione obbligatoria.** Con i tentativi automatici di EF Core si usa `ExecuteInTransactionAsync` di [`TinyAppEngine.EFCore.UnitOfWork`](../src/AppEngine.EFCore.UnitOfWork/README.md).
- **Filtri:** una riga nascosta da un filtro (altro tenant, cancellata) non è restituita né bloccata. Se un'altra transazione la nasconde mentre si attende il blocco, il risultato è `null` ma la riga resta bloccata fino alla fine della transazione.
- **Entità già tracciata:** viene riletta con i valori correnti, dati owned compresi; l'entità restituita è tracciata anche con `NoTracking`; se ha modifiche non salvate il metodo genera `InvalidOperationException`.
- **Limiti:** chiave singola e una sola tabella (no TPT, TPC o entity splitting); si blocca la riga dell'entità, non quelle collegate. L'attesa segue il timeout del comando o del database, e due transazioni che bloccano più righe in ordine diverso possono andare in deadlock.
