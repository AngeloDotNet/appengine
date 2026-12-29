# Come contribuire

Grazie per l'interesse verso AppEngine. Per le **vulnerabilità di sicurezza** non usare issue o pull request: segui [SECURITY.md](SECURITY.md).

## Prima di iniziare

- Per un difetto o una proposta apri una [issue](https://github.com/AngeloDotNet/appengine/issues). Per un lavoro non piccolo attendi un riscontro prima di scrivere codice.
- Serve un SDK .NET 10, nella versione indicata in `global.json`.

## Branch e pull request

1. Fai il fork del repository (chi ha accesso in scrittura crea il branch direttamente).
2. Parti da `develop` con un branch `feature/<descrizione-breve>` o `bugfix/<descrizione-breve>`, in minuscolo con i trattini.
3. Apri la pull request **verso `develop`**, non verso `main`: `main` contiene solo il codice rilasciato.
4. Nella descrizione spiega cosa cambia e perché, come l'hai verificato, le eventuali modifiche incompatibili e la issue collegata (`Closes #N`).

Il merge lo fa chi mantiene il progetto, con squash: il titolo della pull request diventa il messaggio del commit.

## Messaggi di commit

[Conventional Commits](https://www.conventionalcommits.org/it/) in inglese, per i commit e per il titolo della pull request:

```
tipo(scope): descrizione
```

- Tipi: `feat`, `fix`, `refactor`, `perf`, `test`, `docs`, `build`, `ci`, `chore`, `revert`. Lo `scope` è facoltativo.
- Descrizione all'imperativo, minuscola, senza punto finale, al massimo 72 caratteri.
- Una modifica incompatibile si marca con `!` (`feat(efcore)!: ...`).

## Build e test

Prima di aprire la pull request questi comandi devono passare:

```shell
dotnet restore --locked-mode
dotnet format AppEngine.slnx --verify-no-changes --no-restore
dotnet build AppEngine.slnx -c Release --no-restore
dotnet test AppEngine.slnx -c Release --no-build
```

- La CI esegue questi comandi e l’audit dei pacchetti su ogni pull request; una vulnerabilità alta o critica la ferma.
- La CI confronta l’API pubblica dei pacchetti con quella del branch di destinazione: una rottura è ammessa solo se la major in `version.json` è superiore a quella su `main`.
- Gli avvisi di compilazione sono errori.
- Ogni funzionalità nuova arriva con i suoi test; ogni difetto corretto ha un test che lo riproduce.
- I test usano xUnit. Per il database si usa SQLite in memoria, mai il provider InMemory di EF Core.
- Le modifiche che toccano input, autenticazione o dati vanno provate anche con input malevoli.

## Dipendenze

- Solo librerie gratuite con licenza permissiva (MIT, Apache-2.0, BSD). Una dipendenza nuova va concordata in una issue.
- Le versioni stanno solo in `Directory.Packages.props`. Dopo una modifica esegui `dotnet restore` e committa i file `packages.lock.json`.
- Controlla le vulnerabilità con `dotnet list package --vulnerable --include-transitive`.

## Codice e documentazione

- Identificatori in inglese; nullable reference types abilitati.
- Commenti XML in inglese su tipi e membri pubblici; gli altri commenti in italiano.
- README e [CHANGELOG](CHANGELOG.md) sono in italiano e si aggiornano insieme alla modifica.
- Il README di un pacchetto usa queste sezioni, in quest’ordine: Funzionalità, Installazione, Uso, Configurazione, Sicurezza, Note e limiti, Compatibilità, Licenza. Quelle che non servono si omettono.
- Un pacchetto NuGet nuovo, aggiunto a `Directory.Packages.props`, va elencato nella sezione Dipendenze del [README](README.md#dipendenze).
- Nessun segreto, password o dato personale nel codice, nei test o nei log.

## Licenza

I contributi sono distribuiti con la stessa licenza del progetto, [MIT](LICENSE).
