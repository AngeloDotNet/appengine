![AppEngine.Results.Abstractions](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner-results-abstractions.png)

# TinyAppEngine.Results.Abstractions

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Tipi per il risultato di un'operazione, senza dipendenze: si usano anche nei livelli di dominio e applicazione. Fa parte di [AppEngine](https://github.com/AngeloDotNet/appengine).

L'impostazione riprende [OperationResults](https://github.com/marcominerva/OperationResults) di Marco Minerva.

> [!NOTE]
> La conversione in risposte HTTP è in [`TinyAppEngine.Results`](https://github.com/AngeloDotNet/appengine/blob/main/src/AppEngine.Results/README.md) 2.0.

## Funzionalità

- `Result` e `Result<T>`: esito di un'operazione, con o senza contenuto.
- `FailureReason`: motivo del fallimento.
- `ValidationError`: errore di un campo.
- `PaginatedList<T>`: pagina di elementi, con `PageNumber` da 1.
- `Map` e `MapPaginated`: conversione del contenuto, mantenendo l'esito.
- Un successo senza contenuto resta tale anche verso un tipo valore: `Content` vale `0` o `false`, ma `TryGetContent` restituisce `false` e la risposta HTTP è 204.
- `ByteArrayFileContent` e `StreamFileContent`: file restituiti da un'operazione.

## Installazione

Serve il **.NET 10 SDK**. Il pacchetto è sul feed privato BaGet: la configurazione di `nuget.config` è in [Installazione](https://github.com/AngeloDotNet/appengine/blob/main/docs/installazione.md).

```shell
dotnet add package TinyAppEngine.Results.Abstractions
```

## Uso

```csharp
using AppEngine.Results;

public sealed record Person(Guid Id, string Name);

public sealed class PersonService
{
    private readonly Dictionary<Guid, Person> people = [];

    public Result<Person> Get(Guid id)
        => people.TryGetValue(id, out var person)
            ? person
            : Result.Fail(FailureReason.NotFound, "ERROR_PERSON_NOT_FOUND");

    public Result<Person> Add(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result<Person>.Invalid([new ValidationError(nameof(name), "ERROR_NAME_REQUIRED")]);
        }

        var person = new Person(Guid.NewGuid(), name);
        people.Add(person.Id, person);

        return person;
    }
}
```

## Sicurezza

- `ErrorKey` ed `ErrorDetail` sono pensati per chi chiama: passare una chiave di traduzione, mai `exception.Message` né dati inseriti dall'utente.
- `Exception` serve solo ai log: non va mai inclusa in una risposta.

## Compatibilità

- **Framework:** .NET 10 (`net10.0`).
- **Dipendenze:** nessuna.
- **Pacchetti AppEngine:** nessuno.

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
