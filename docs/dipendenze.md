# Dipendenze

[← README principale](../README.md)

Sono elencati tutti i pacchetti NuGet che il repository dichiara. Le versioni stanno solo in [Directory.Packages.props](../Directory.Packages.props). Le dipendenze transitive si vedono con `dotnet list package --include-transitive`.

## Arrivano a chi installa i pacchetti

I nomi in «Usato da» sono senza il prefisso `TinyAppEngine.`; oltre a questi i pacchetti usano il framework condiviso `Microsoft.AspNetCore.App`.

| Pacchetto NuGet | Autore | Licenza | Usato da |
|---|---|---|---|
| [`Asp.Versioning.Http`](https://www.nuget.org/packages/Asp.Versioning.Http) | .NET Foundation and Contributors | MIT | OpenApi |
| [`Asp.Versioning.Mvc.ApiExplorer`](https://www.nuget.org/packages/Asp.Versioning.Mvc.ApiExplorer) | .NET Foundation and Contributors | MIT | OpenApi |
| [`Asp.Versioning.OpenApi`](https://www.nuget.org/packages/Asp.Versioning.OpenApi) | .NET Foundation and Contributors | MIT | OpenApi |
| [`FluentValidation`](https://www.nuget.org/packages/FluentValidation) | Jeremy Skinner | Apache-2.0 | Validations (tramite il pacchetto seguente) |
| [`FluentValidation.DependencyInjectionExtensions`](https://www.nuget.org/packages/FluentValidation.DependencyInjectionExtensions) | Jeremy Skinner | Apache-2.0 | Validations |
| [`Microsoft.AspNetCore.Authentication.JwtBearer`](https://www.nuget.org/packages/Microsoft.AspNetCore.Authentication.JwtBearer) | Microsoft | MIT | Auth, Auth.Keycloak |
| [`Microsoft.AspNetCore.OpenApi`](https://www.nuget.org/packages/Microsoft.AspNetCore.OpenApi) | Microsoft | MIT | `TinyAppEngine`, OpenApi |
| [`Microsoft.Bcl.Cryptography`](https://www.nuget.org/packages/Microsoft.Bcl.Cryptography) | Microsoft | MIT | Auth, Auth.Keycloak |
| [`Microsoft.EntityFrameworkCore`](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore) | Microsoft | MIT | EFCore, EFCore.Repositories, EFCore.UnitOfWork, Licensing, Permissions |
| [`Microsoft.EntityFrameworkCore.Relational`](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore.Relational) | Microsoft | MIT | EFCore, EFCore.UnitOfWork, Licensing, Permissions |
| [`Microsoft.Extensions.Caching.StackExchangeRedis`](https://www.nuget.org/packages/Microsoft.Extensions.Caching.StackExchangeRedis) | Microsoft | MIT | Caching.Redis |
| [`Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore`](https://www.nuget.org/packages/Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore) | Microsoft | MIT | HealthChecks |
| [`Scalar.AspNetCore`](https://www.nuget.org/packages/Scalar.AspNetCore) | Scalar | MIT | OpenApi |
| [`Serilog.AspNetCore`](https://www.nuget.org/packages/Serilog.AspNetCore) | Microsoft, Serilog Contributors | Apache-2.0 | Logging.Serilog |
| [`Swashbuckle.AspNetCore.SwaggerUI`](https://www.nuget.org/packages/Swashbuckle.AspNetCore.SwaggerUI) | domaindrivendev | MIT | OpenApi |
| [`ZiggyCreatures.FusionCache`](https://www.nuget.org/packages/ZiggyCreatures.FusionCache) | Jody Donetti | MIT | Caching |
| [`StackExchange.Redis`](https://www.nuget.org/packages/StackExchange.Redis) | Stack Exchange | MIT | Idempotency.Redis |
| [`ZiggyCreatures.FusionCache.Backplane.StackExchangeRedis`](https://www.nuget.org/packages/ZiggyCreatures.FusionCache.Backplane.StackExchangeRedis) | Jody Donetti | MIT | Caching.Redis |
| [`ZiggyCreatures.FusionCache.Serialization.SystemTextJson`](https://www.nuget.org/packages/ZiggyCreatures.FusionCache.Serialization.SystemTextJson) | Jody Donetti | MIT | Caching.Redis |

## Solo per build e test

| Pacchetto NuGet | Autore | Licenza | Usato da |
|---|---|---|---|
| [`coverlet.collector`](https://www.nuget.org/packages/coverlet.collector) | tonerdo | MIT | test: copertura del codice |
| [`Microsoft.AspNetCore.TestHost`](https://www.nuget.org/packages/Microsoft.AspNetCore.TestHost) | Microsoft | MIT | test: server in memoria |
| [`Microsoft.EntityFrameworkCore.Sqlite`](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore.Sqlite) | Microsoft | MIT | test: database SQLite in memoria |
| [`Microsoft.EntityFrameworkCore.SqlServer`](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore.SqlServer) | Microsoft | MIT | test: blocco di riga su SQL Server |
| [`Microsoft.NET.Test.Sdk`](https://www.nuget.org/packages/Microsoft.NET.Test.Sdk) | Microsoft | MIT | test: esecuzione |
| [`Nerdbank.GitVersioning`](https://www.nuget.org/packages/Nerdbank.GitVersioning) | Andrew Arnott | MIT | build: numero di versione dei pacchetti |
| [`Npgsql.EntityFrameworkCore.PostgreSQL`](https://www.nuget.org/packages/Npgsql.EntityFrameworkCore.PostgreSQL) | Npgsql | PostgreSQL | test: blocco di riga su PostgreSQL |
| [`xunit`](https://www.nuget.org/packages/xunit) | James Newkirk, Brad Wilson | Apache-2.0 | test |
| [`xunit.runner.visualstudio`](https://www.nuget.org/packages/xunit.runner.visualstudio) | James Newkirk, Brad Wilson | Apache-2.0 | test: esecuzione |
| [`ZiggyCreatures.FusionCache.Backplane.Memory`](https://www.nuget.org/packages/ZiggyCreatures.FusionCache.Backplane.Memory) | Jody Donetti | MIT | test: backplane in memoria |
