![AppEngine.CorrelationId](https://raw.githubusercontent.com/AngeloDotNet/appengine/main/docs/images/banner-correlationid.png)

# TinyAppEngine.CorrelationId

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Licenza MIT](https://img.shields.io/badge/licenza-MIT-green)

Assegna a ogni richiesta un identificativo, lo restituisce nella risposta e lo aggiunge ai log, per seguire una richiesta tra più servizi.

---

## Funzionalità

- intestazione `X-Correlation-Id`, con nome modificabile;
- valore del client mantenuto se valido, altrimenti generato dal server, senza rifiutare la richiesta;
- `CorrelationId` nello scope dei log;
- `GetCorrelationId()` per leggerlo dal codice.

---

## Installazione

Serve il **.NET 10 SDK**. Il pacchetto è sul feed privato BaGet: la configurazione di `nuget.config` è in [Installazione](https://github.com/AngeloDotNet/appengine/blob/main/docs/installazione.md).

```bash
dotnet add package TinyAppEngine.CorrelationId
```

---

## Uso

```csharp
using AppEngine.CorrelationId;

builder.Services.AddEngineCorrelationId(builder.Configuration);

var app = builder.Build();

app.UseEngineCorrelationId(); // per primo, così i log di ciò che segue hanno l'identificativo
```

Per passarlo a un altro servizio:

```csharp
using AppEngine.CorrelationId.Options;
using Microsoft.Extensions.Options;

builder.Services.AddHttpClient();

app.MapGet("/orders", async (HttpContext context, IHttpClientFactory factory, IOptions<CorrelationIdSettings> settings, CancellationToken cancellationToken) =>
{
    using var request = new HttpRequestMessage(HttpMethod.Get, "https://catalog.internal/products");
    request.Headers.Add(settings.Value.HeaderName, context.GetCorrelationId());

    using var client = factory.CreateClient();
    using var response = await client.SendAsync(request, cancellationToken);
    // ...
});
```

---

## Configurazione

```json
{
  "CorrelationId": {
    "HeaderName": "X-Correlation-Id"
  }
}
```

| Chiave | Predefinito | Significato |
| --- | --- | --- |
| `HeaderName` | `X-Correlation-Id` | Intestazione di richiesta e di risposta |

L'applicazione non parte se:

- il nome non è valido;
- il nome è riservato: `Authorization`, `Connection`, `Content-Length`, `Content-Type`, `Cookie`, `Host`, `Set-Cookie` o `Transfer-Encoding`;
- la sezione ha una chiave sconosciuta;
- manca `AddEngineCorrelationId`.

---

## Valori accettati

Il valore del client viene mantenuto solo se:

- l'intestazione compare una volta sola;
- è lungo al massimo 128 caratteri;
- contiene solo lettere e numeri ASCII, `-`, `_` e `.`.

In ogni altro caso il server ne genera uno (32 caratteri esadecimali) e sostituisce anche l'intestazione della richiesta, così il resto dell'applicazione non vede il valore scartato.

---

## Log

L'identificativo è nello scope dei log, con il nome `CorrelationId`. Il provider deve includere gli scope. Con quello della console:

```json
{
  "Logging": {
    "Console": {
      "FormatterOptions": {
        "IncludeScopes": true
      }
    }
  }
}
```

Con Serilog, nei log scritti con `ILogger` è una proprietà dell'evento: compare nei formati JSON, oppure in un `outputTemplate` che contiene `{CorrelationId}`.

Il riepilogo di richiesta di `UseSerilogRequestLogging` non passa da `ILogger` e non la include. Per aggiungerla:

```csharp
app.UseSerilogRequestLogging(options => options.EnrichDiagnosticContext =
    (diagnosticContext, context) => diagnosticContext.Set("CorrelationId", context.GetCorrelationId()));
```

---

## Note e limiti

- L'identificativo serve a collegare i log: lo può scegliere il client, quindi non va usato per autorizzare né considerato unico.
- Non viene aggiunto da solo alle chiamate in uscita.
- Un client nel browser, su un'altra origine, legge l'intestazione di risposta solo se la politica CORS la espone, con `WithExposedHeaders("X-Correlation-Id")` (o il nome configurato).
- Non sostituisce il tracciamento distribuito di OpenTelemetry e non cambia il `traceId` di `ProblemDetails`.

---

## Compatibilità

- **Framework:** .NET 10 (`net10.0`), ASP.NET Core 10.
- **Dipendenze:** nessuna oltre ad ASP.NET Core.

---

## Licenza

Distribuito con licenza MIT: vedi [LICENSE](https://github.com/AngeloDotNet/appengine/blob/main/LICENSE).
