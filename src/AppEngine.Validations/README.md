![AppEngine.Validations](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner-validations.png)

# TinyAppEngine.Validations

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Validazione delle richieste delle minimal API con [FluentValidation](https://docs.fluentvalidation.net). Fa parte di [AppEngine](https://github.com/AngeloDotNet/appengine).

## Funzionalità

- `WithValidation<TModel>()`: filtro che valida il corpo della richiesta prima di eseguire l'endpoint.
- `AddValidatorsFromAssembly<T>()`: registra tutti i validatori dell'assembly che contiene `T`.
- `ConfigureValidation(...)`: formato degli errori e titolo della risposta.

## Installazione

Serve il **.NET 10 SDK**. Il pacchetto è sul feed privato BaGet: la configurazione di `nuget.config` è in [Installazione](https://github.com/AngeloDotNet/appengine/blob/main/docs/installazione.md).

```shell
dotnet add package TinyAppEngine.Validations
```

## Uso

```csharp
using AppEngine.Validations.DependencyInjection;
using AppEngine.Validations.Validation;
using FluentValidation;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddValidatorsFromAssembly<CreateUserValidator>();
builder.Services.ConfigureValidation(options => options.ErrorResponseFormat = ErrorResponseFormat.List);

var app = builder.Build();

app.MapPost("/users", (CreateUserRequest request) => TypedResults.Ok(request))
    .WithValidation<CreateUserRequest>();

app.Run();

public sealed record CreateUserRequest(string Name, string Email);

public sealed class CreateUserValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUserValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
    }
}
```

### Risposta in caso di errore

Stato `422` in formato ProblemDetails, con `traceId` ed `errors`. Il titolo predefinito è la chiave di traduzione `ERROR_VALIDATION`; i messaggi per campo sono quelli dei validatori, quindi per usare chiavi proprie si imposta `WithMessage`. Il formato di `errors` si sceglie con `ErrorResponseFormat`:

| Valore | Forma di `errors` |
|---|---|
| `Default` | oggetto con il nome del campo come chiave e l'elenco dei messaggi come valore |
| `List` | elenco di oggetti `{ "name": "...", "message": "..." }` |

Il titolo si personalizza con `ValidationErrorTitleMessageFactory`.

Gli errori che avvengono prima della validazione restano quelli di ASP.NET Core: `400` per il JSON malformato o con tipi errati, `413` per un corpo oltre il limite del server. Per avere anche questi in formato ProblemDetails:

```csharp
builder.Services.AddProblemDetails();

var app = builder.Build();
app.UseStatusCodePages();
```

## Sicurezza

- `WithValidation<TModel>()` valida solo il corpo della richiesta: parametri di query, di route e intestazioni vanno validati a parte.
- La validazione non sostituisce l'autorizzazione né i controlli di proprietà dei dati: vanno aggiunti sull'endpoint.

## Compatibilità

- **Framework:** .NET 10 (`net10.0`), ASP.NET Core 10.
- **Dipendenze:** `FluentValidation` e `FluentValidation.DependencyInjectionExtensions` 12.2.0, fissate in `Directory.Packages.props`.
- **Pacchetti AppEngine:** nessuno.

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
