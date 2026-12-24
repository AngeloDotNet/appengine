# Changelog

Registro degli interventi sul progetto, uno per intervento, con i giorni più recenti in alto.

## 2026-12-24

### SDK fissato, versioni centralizzate e lock file

**Perché:** la build usava l'SDK più recente installato (11, non LTS), le versioni dei pacchetti erano ripetute nei singoli progetti e il restore non era riproducibile.

**Cosa / Dove:** `global.json` richiede un SDK .NET 10; `Directory.Packages.props` raccoglie le versioni dei pacchetti e attiva i lock file, aggiunti per i quattro pacchetti e i quattro progetti di test; i workflow `publish*.yml` ripristinano con `--locked-mode`; aggiornata `AppEngine.slnx`, che elencava ancora `PLAN.md`.

**Verifica:** build Release senza errori (42 avvisi, come prima), 325 test superati, pacchetti risolti identici a prima. I workflow non sono stati eseguiti in CI.

**Note:** `Directory.Packages.props` è fuori dalle cartelle dei progetti: un cambio di versione avvia la pubblicazione perché modifica i `packages.lock.json` sotto `src/`.

### Commenti XML corretti

**Perché:** quattro commenti descrivevano un comportamento diverso da quello del codice.

**Cosa / Dove:** corretti `GetDescription` e `GetFlags` (`EnumExtensions.cs`), `HasValue` (`StringExtensions.cs`) e `AddPersistence` (`AppEngine.EFCore`); completati i commenti dei due interceptor e di `HttpContextEnricher`. In `AppEngine.Tools` corretti `AddHttpJsonOptions`, `ApiDocumentationTool`, `WriteNumberAsString`, `HasValue`, il middleware di Swagger, `CreateResponse`/`ToResponse`, `TryGetContent` e `ClaimExtensions.Update`.

**Verifica:** build Release senza errori (42 avvisi), 325 test superati.

### README riscritti e banner

**Perché:** i README erano in inglese, con la stessa introduzione generica e un albero di cartelle che non esisteva più.

**Cosa / Dove:** `README.md` e i README di `AppEngine.EFCore`, `AppEngine.Tools` e `AppEngine.Validations` riscritti in italiano, con esempi d'uso e note di comportamento; quattro banner in `docs/images/`. Aggiunto `.gitattributes` per la gestione delle fine riga.

**Verifica:** gli esempi compilano contro i pacchetti pubblicati sul feed (TinyAppEngine 1.0.69, EFCore 1.0.35, Tools 1.0.142, Validations 1.0.21) e le app di prova rispondono come descritto. Il codice delle librerie non è cambiato.

**Note:** banner e link usano URL assoluti su `main`, perché i README finiscono nei pacchetti NuGet: le immagini si vedono solo dopo il merge su `main`, e i pacchetti le mostrano dalla pubblicazione successiva. Il README di `TinyAppEngine` è quello della radice.

### Aggiornamento di Scalar.AspNetCore

**Perché:** la versione 2.21.0 era rimasta indietro di una versione maggiore.

**Cosa / Dove:** `src/AppEngine.Tools/AppEngine.Tools.csproj`: `Scalar.AspNetCore` da 2.21.0 a 3.6.0. Nessuna modifica al codice.

**Verifica:** su un clone pulito del branch, test 325 su 325 superati e nessun pacchetto vulnerabile in `AppEngine.Tools`; la pagina `/scalar`, servita da un'app di prova, risponde come con la 2.21.0.

**Note:** la 3.0.0 di Scalar non supporta più .NET 8 e 9 (il progetto usa .NET 10). Nessun test del progetto copre Scalar e la pagina non è stata provata in un browser.

### Descrizioni e tag dei pacchetti

**Perché:** i quattro pacchetti avevano la stessa descrizione generica e nessun tag di ricerca.

**Cosa / Dove:** `src/*/*.csproj`: `Description` specifica per ogni pacchetto e nuovo `PackageTags`.

**Verifica:** su un clone pulito del branch, build e test, e controllo dei metadati nei pacchetti creati con `dotnet pack`.

### Regole Git in CLAUDE.md

**Perché:** la riga sul Git non corrispondeva più alle regole del kit.

**Cosa / Dove:** `CLAUDE.md`, sezione «Generale»: commit locali senza conferma; push, PR, tag e rilasci solo con il via; merge delle PR all'utente.

**Verifica:** solo documentazione, nessuna build.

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

### Regole di sicurezza degli analyzer

**Perché:** allineare il progetto alle regole di sviluppo aggiornate, che chiedono che gli usi crittografici e di deserializzazione non sicuri facciano fallire la build.

**Cosa / Dove:**
- `.editorconfig`: aggiunte le severità di `CA5350`, `CA5351`, `CA5358`, `CA5379`, `CA5390`, `CA5403`, `CA2100`, `CA5369`, `CA5372`, `CA2300`, `CA2301`, `CA2302` (errore) e `CA5394` (avviso). Le impostazioni di stile non sono cambiate.

**Verifica:** `dotnet build -c Release` con 0 errori e 46 avvisi, nessuno dalle regole aggiunte. Test: 325 su 325 superati (Core 118, Validations 15, EFCore 73, Tools 119).

**Note:** tra gli avvisi c'è `NU1903` sul pacchetto transitivo `Microsoft.Bcl.Cryptography` 10.0.2 (gravità alta, GHSA-jhxf-6qff-p2jg), in `AppEngine.Tools` e `AppEngine.Tools.Tests`: corretto dall'intervento sopra.

## 2026-11-14

### Commenti XML sull'API pubblica

**Perché:** la regola di progetto richiede commenti XML in inglese su tutti i tipi e i membri pubblici; il warning `CS1591` era silenziato in attesa di questo lavoro (fase 3 del vecchio `PLAN.md`).

**Cosa / Dove:**
- Aggiunti commenti `<summary>` (e `<param>`, `<returns>` dove servono) in inglese in `AppEngine`, `AppEngine.EFCore`, `AppEngine.Tools` e `AppEngine.Validations`: entità e interfacce base, interceptor, repository e Unit of Work, servizi (utente corrente, JWT, fuso orario), estensioni di OpenAPI, risultati delle operazioni, convertitori di serializzazione, opzioni, routing e logging.
- Rimosso il `NoWarn` di `CS1591` da `src/Directory.Build.props`: da ora un membro pubblico senza commento è segnalato dal build.
- Rimosso un commento di codice morto in `ValidatorFilter.cs`.
- `CLAUDE.md`: aggiunte le sezioni delle regole copiate, delle scelte di progetto (engine v2) e delle eccezioni alle regole globali; rimossi `PLAN.md` e `.github/instructions/copilot.instructions.md`, sostituiti dalle issue del piano (#101) e dalle regole in `.claude/rules/`.

**Verifica:** `dotnet build -c Release` con 0 errori e 0 warning `CS1591`; restano 42 warning già presenti (analyzer `CA1304`, `CA1305`, `CA1310`, `CA1311`, `CA1805`, `CA1860`, `AD0001`, `AV0029`, `CS0618`, `CS8601`), non toccati da questo intervento. Test: 325 su 325 superati (Core 118, Validations 15, EFCore 73, Tools 119).

**Note:** `README.md` non è stato modificato perché non descrive le parti toccate; il suo albero delle cartelle è però datato (cita `TinyAppEngine`). Nessun file di versione cambiato; i commit sono stati creati il 2026-12-24.
