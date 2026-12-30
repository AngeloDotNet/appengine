# Il metapacchetto TinyAppEngine

[← README principale](../README.md)

`TinyAppEngine` offre le proprie estensioni e la registrazione degli endpoint, e porta con sé i dieci pacchetti non opzionali: vedi le [tabelle dei pacchetti](../README.md#pacchetti).

## Endpoint minimal API

Ogni gruppo di endpoint implementa `IEndpointRouteHandlerBuilder`; la registrazione avviene con una sola chiamata.

```csharp
using AppEngine.Interfaces;
using AppEngine.Routing;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapEndpoints(); // tutte le classi dell'assembly chiamante
app.Run();

public sealed class PingEndpoints : IEndpointRouteHandlerBuilder
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints)
        => endpoints.MapGet("/ping", () => TypedResults.Ok("pong"))
            .ProducesDefaultProblem(StatusCodes.Status500InternalServerError);
}
```

## Estensioni

```csharp
using AppEngine.Enums;
using AppEngine.Extensions;

var id = Guid.Empty.GetValueOrCreateNew(GuidVersion.Version7);
var inRange = 5.IsBetween(1, 10);                          // true
var names = new[] { "Anna", "Luca" };
var filtered = names.WhereIf(true, n => n.StartsWith('A')); // Anna
var hasItems = names.HasItems();                            // true
```

| Ambito | Estensioni principali |
|---|---|
| Stringhe | `HasValue`, `GetValueOrDefault`, `EqualsIgnoreCase`, `ContainsIgnoreCase`, `StartsWithIgnoreCase`, `EndsWithIgnoreCase`, `ReplaceIgnoreCase`, `FirstCharToUpper` |
| Date e orari | `ToDateOnly`, `ToTimeOnly`, `ToDateTimeOffset`, con fuso orario facoltativo |
| Enum | `GetDescription`, `GetDescriptions`, `GetFlags` |
| GUID | `IsEmpty`, `HasValue`, `GetValueOrDefault`, `GetValueOrCreateNew` (versione 4 o 7) |
| Collezioni | `WhereIf`, `ForEach`, `ForEachAsync`, `SelectAsync`, `ToListAsync`, `EmptyIfNull`, `IsNullOrEmpty`, `HasItems`, `GetCount`, `Remove` |
| Confronti | `IsBetween`, con estremi inclusi o esclusi (`BoundaryType`) |

`FirstCharToUpper` non dipende dalla cultura corrente.

## Altro sugli endpoint

- `MapEndpoints` accetta un assembly e un filtro sui tipi; `MapEndpointsFromAssemblyContaining<T>()` usa l'assembly di `T`, `MapEndpoints<T>()` registra una sola classe.
- `ForEach` ed `ForEachAsync` restituiscono gli elementi su cui hanno eseguito l'azione: la collezione di partenza, oppure una lista quando la sequenza è differita. In questo secondo caso tutti gli elementi letti restano in memoria: per una sequenza molto lunga o senza fine usare un normale `foreach`.
- Per il documento OpenAPI: `ProducesDefaultProblem(...)` dichiara gli stati di errore, `WithResponseDescription(stato, testo)` descrive una risposta, `WithLocationHeader()` dichiara l'intestazione `Location`.
