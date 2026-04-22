# Konfigurace
<!--type:page-->
<!--tags:config,settings-->
<!--related:GettingStarted,HubMonitoring,BufferManagement-->
----

Každá komponenta Abdul má vlastní nastavení v `appsettings.json`.

## Babel Hub

Konfigurace pod `Abdul:Hub` v `appsettings.json` Babel Hub:

- **Federation** — Inter-hub mesh, objevování peerů, heartbeat
- **Buffer** — Hybridní strategie bufferu pro přenosy (Auto, MemoryPipe, DiskPipe, DiskOnly)
- **TransferHub** — Velikost SignalR zpráv, limity paralelních invokací
- **MonitorHub** — Dávkování událostí, limity odběratelů
- **Demand** — Cache souborů na vyžádání, TTL, automatické opakování

## Atlas Service

Konfigurace pod `Abdul:Atlas`:

- **FileSystem** — AllowedPaths, DeniedPaths, zpracování symlinků, cross-mount, sledování souborů
- **Impersonation** — Režim LDAP group proxy, výchozí politika
- **Transfer** — Velikost chunku, komprese, souběžnost, velikosti bufferu

## Emin Service

Konfigurace pod `Abdul:Emin`:

- **Obecné** — Písmeno disku (Windows), přípojný bod (Linux), štítek, URL hubu
- **Cache** — TTL metadat, velikost obsahové cache, nastavení prefetch
- **FileSystem** — Režim jen pro čtení, max velikost souboru, rozlišování velikosti písmen

Podívejte se na dokumentaci jednotlivých komponent pro detailní reference nastavení.