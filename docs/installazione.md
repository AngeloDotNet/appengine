# Installazione

[← README principale](../README.md)

Serve il **.NET 10 SDK**.

I pacchetti sono pubblicati su un feed NuGet privato (BaGet), da aggiungere al file `nuget.config` della soluzione:

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
    <add key="Baget" value="http://nuget.aepserver.it/v3/index.json" allowInsecureConnections="true" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="nuget.org">
      <package pattern="*" />
    </packageSource>
    <packageSource key="Baget">
      <package pattern="TinyAppEngine*" />
    </packageSource>
  </packageSourceMapping>
  <activePackageSource>
    <add key="All" value="(Aggregate source)" />
  </activePackageSource>
</configuration>
```

In Visual Studio, per vedere insieme i pacchetti di tutte le sorgenti, scegli **All** nel menu **Package source** della finestra di gestione dei pacchetti. La sezione `activePackageSource` indica la stessa scelta, ma per la documentazione di NuGet vale solo per le versioni 2.x: quelle successive possono ignorarla.

> [!WARNING]
> Il feed usa HTTP, quindi la connessione non è cifrata: va usato solo da reti fidate. Il `packageSourceMapping` qui sopra limita il feed ai soli pacchetti `TinyAppEngine*`.

```shell
dotnet add package TinyAppEngine
```
