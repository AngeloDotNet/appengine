# Changelog

Registro degli interventi sul progetto, uno per intervento, con i giorni più recenti in alto.

## 2026-12-24

### Aggiornamento di Scalar.AspNetCore

**Perché:** la versione 2.21.0 era rimasta indietro di una versione maggiore.

**Cosa / Dove:** `src/AppEngine.Tools/AppEngine.Tools.csproj`: `Scalar.AspNetCore` da 2.21.0 a 3.6.0. Nessuna modifica al codice.

**Verifica:** su un clone pulito del branch, test 325 su 325 superati e nessun pacchetto vulnerabile in `AppEngine.Tools`; la pagina `/scalar`, servita da un'app di prova, risponde come con la 2.21.0.

**Note:** la 3.0.0 di Scalar non supporta più .NET 8 e 9 (il progetto usa .NET 10). Nessun test del progetto copre Scalar e la pagina non è stata provata in un browser.

### Descrizioni e tag dei pacchetti

**Perché:** i quattro pacchetti avevano la stessa descrizione generica e nessun tag di ricerca.

**Cosa / Dove:** `src/*/*.csproj`: `Description` specifica per ogni pacchetto e nuovo `PackageTags`.

**Verifica:** su un clone pulito del branch, build e test, e controllo dei metadati nei pacchetti creati con `dotnet pack`.

### Icone dei pacchetti

**Perché:** i quattro pacchetti usavano la stessa icona e non si distinguevano su NuGet.

**Cosa / Dove:**
- `src/*/icon.png`: un'icona per pacchetto (ingranaggio per il core, database per EFCore, chiave inglese per Tools, scudo per Validations); i `.csproj` includono la propria al posto di `LibraryTools.png`.

**Verifica:** su un clone pulito del branch, test 325 su 325 superati; `dotnet pack -c Release` crea i quattro pacchetti, e ognuno contiene la propria `icon.png`.

**Note:** al merge su `main` i workflow di pubblicazione pubblicano i quattro pacchetti, ancora in versione 1.0.x: la 2.0 è riservata all'engine v2.

### Aggiornamento delle dipendenze e di Dependabot

**Perché:** le PR di Dependabot puntavano a `main`, fuori dal flusso con `develop`, e proponevano versioni superate o di .NET non LTS.

**Cosa / Dove:**
- `src/`: EF Core, OpenApi e `JwtBearer` 10.0.16, `Scalar.AspNetCore` 2.21.0, `Swashbuckle.AspNetCore.SwaggerUI` 11.0.1 (salto di versione maggiore).
- `tests/`: `TestHost` ed EF Core Sqlite 10.0.16, `Microsoft.NET.Test.Sdk` 18.13.0, `xunit.runner.visualstudio` 4.0.2, `coverlet.collector` 10.1.1.
- `.github/dependabot.yml`: PR verso `develop`, messaggi `build(deps)`, ignorate le versioni maggiori dei pacchetti legati a .NET.

**Verifica:** su un clone pulito del branch, `dotnet build -c Release` con 0 errori e nessun nuovo avviso rispetto a `develop` (spariti i `NU1903`); test: 325 su 325 superati. Nessun pacchetto vulnerabile. SwaggerUI risponde 200 su pagina e risorse.

**Note:** la configurazione di Dependabot vale quando arriva su `main`, e richiede `develop` pubblicato su GitHub.

### Correzione della vulnerabilità di Microsoft.Bcl.Cryptography

**Perché:** la versione 10.0.2, portata da `Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.14 tramite `Microsoft.IdentityModel.*` 8.19.2, è vulnerabile a un blocco del servizio (CVE-2026-128145, GHSA-jhxf-6qff-p2jg, gravità alta). Aggiornare il solo `JwtBearer` alla 10.0.16 non basta.

**Cosa / Dove:**
- `src/AppEngine.Tools/AppEngine.Tools.csproj`: aggiunto il riferimento diretto a `Microsoft.Bcl.Cryptography` 10.0.16 (licenza MIT), che vale anche per chi installa `TinyAppEngine.Tools`.

**Verifica:** `dotnet build -c Release` con 0 errori e 42 avvisi, nessun `NU1903`. `dotnet list package --vulnerable --include-transitive`: nessun pacchetto vulnerabile negli 8 progetti. Test: 325 su 325 superati (Core 118, Validations 15, EFCore 73, Tools 119).

**Note:** il riferimento diretto si potrà togliere quando `JwtBearer` porterà da solo una versione corretta.
