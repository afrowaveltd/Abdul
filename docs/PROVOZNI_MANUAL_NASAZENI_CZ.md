# Abdul – Provozní manuál nasazení a konfigurace (CZ)

Tento dokument popisuje nasazení řešení Abdul do reálného provozu pro projekty:

- `Babel.Hub` (.NET 9, ASP.NET Core + SignalR + Blazor server components)
- `Babel.Admin` (.NET 9, Blazor)
- `Atlas.Service` (.NET 9 Worker)
- `Emin.Service` (.NET 9 Worker)
- `Caduceus.App` (desktop klient)
- `Dalu.App` (CLI klient)

## 1) Předpoklady

- .NET SDK/Runtime 9.0 na cílových hostech
- Reverzní proxy s TLS (doporučeno Nginx / Apache / IIS)
- DNS záznamy pro produkční domény
- Síťová konektivita mezi komponentami (Hub ↔ služby ↔ klienti)
- Pro LDAP/AD autentizaci:
  - dostupný LDAP server
  - servisní účet a heslo
  - správně nastavený `SearchBase`

## 2) Produkční topologie (doporučená)

- **Babel.Hub** běží jako centrální backend (SignalR huby + health + Blazor komponenty).
- **Babel.Admin** běží odděleně jako administrátorské UI.
- **Atlas.Service** běží blízko datového úložiště.
- **Emin.Service** běží na stanicích/serverech, kde se mountuje virtuální FS.
- **Caduceus.App** a **Dalu.App** jsou klienti.

## 3) Konfigurace jednotlivých projektů

Konfigurujte přes:

- `appsettings.json` + `appsettings.Production.json`
- environment variables (`Sekce__Podsekce__Klic`)
- tajemství vždy mimo repozitář (vault / secret store)

---

### 3.1 Babel.Hub (`src/Babel/Babel.Hub/appsettings.json`)

Klíčová sekce: `Abdul:Hub`

- `Id`: identifikátor hubu
- `Federation`: multi-hub režim
- `Buffer`: řízení RAM/disk bufferu
- `TransferHub`, `MonitorHub`: limity SignalR
- `Demand`: cache on-demand souborů
- `Ldap`:
  - `Server`, `Port`, `Domain`, `SearchBase`
  - `ServiceAccountDn`, `ServiceAccountPassword` (tajemství)
  - `UseTls` (v produkci doporučeno `true`)
  - `AdminGroup`, `DefaultPolicy`

`Program.cs` aktuálně binduje URL:

- `http://0.0.0.0:5100`
- `http://0.0.0.0:5101`
- `http://0.0.0.0:5102`
- `http://0.0.0.0:5103`

Mapované endpointy:

- `/hubs/control`
- `/hubs/transfer`
- `/hubs/monitor`
- `/hubs/federation`
- `/health`

> Doporučení: v produkci terminovat TLS na reverzní proxy a publikovat pouze HTTPS endpointy.

---

### 3.2 Babel.Admin (`src/Babel/Babel.Admin/appsettings.json`)

Klíčová sekce: `Abdul:Admin`

- `MonitorHubUrl`: URL monitor hubu (v produkci použít HTTPS a veřejnou/privátní doménu dle architektury)

Aplikace používá `UseHttpsRedirection()`, proto je vhodné mít správně předaný `X-Forwarded-Proto` z proxy.

---

### 3.3 Atlas.Service (`src/Atlas/Atlas.Service/appsettings.json`)

Klíčová sekce: `Abdul:Atlas`

- `Id`
- `HubUrl` (typicky `https://<hub-domain>/hubs/control`)
- `FileSystem`:
  - `AllowedPaths` (v produkci povinně omezit)
  - `DeniedPaths`
  - `AllowCrossMount`, `FollowSymlinks`
  - `MaxFileSize`, `WatchChanges`, `WatchDebounceMs`
- `Impersonation`: `Mode`, `DefaultPolicy`
- `Transfer`: chunk size, komprese, paralelismus

Detailní reference: `src/Atlas/Atlas.Service/Docs/configuration.md`

---

### 3.4 Emin.Service (`src/Emin/Emin.Service/appsettings.json`)

Klíčová sekce: `Abdul:Emin`

- `DriveLetter` (Windows), `MountPoint` (Linux)
- `Label`
- `HubUrl`, `TransferHubUrl`
- `Cache` (TTL, limity, prefetch)
- `FileSystem` (`ReadOnly`, `MaxFileSizeMb`, `CaseSensitive`)

Závislosti:

- Windows: Dokany 2.x
- Linux: FUSE 3.x

Detailní reference: `src/Emin/Emin.Service/Docs/configuration.md`

---

### 3.5 Caduceus.App (`src/Caduceus/Caduceus.App/appsettings.json`)

Klíčová sekce: `Abdul:Caduceus`

- `HubUrl`
- `TransferUrl`

Desktop klient načítá konfiguraci z `appsettings.json` vedle binárky.

---

### 3.6 Dalu.App (`src/Dalu/Dalu.App/appsettings.json`)

Klíčová sekce: `Abdul:Dalu`

- `HubUrl`
- `KeyBindings`
- `Theme`
- volitelně `Username`, `Locale`

`HubUrl` lze přepsat argumentem CLI při startu.

## 4) Bezpečnostní baseline pro produkci

1. Zapnout TLS end-to-end (minimálně od klienta po proxy).
2. Přesunout citlivé údaje z `appsettings*.json` do secret store.
3. Omezit CORS na konkrétní originy.
4. Povolit pouze nutné porty na firewallu.
5. Spouštět služby pod dedikovanými účty s minimálními oprávněními.
6. Nastavit rotaci logů a retention.

## 5) Build a publish

Z root repozitáře:

- `dotnet restore`
- `dotnet build -c Release`

Publikace jednotlivých serverových projektů:

- `dotnet publish src/Babel/Babel.Hub/Babel.Hub.csproj -c Release -o ./publish/Babel.Hub`
- `dotnet publish src/Babel/Babel.Admin/Babel.Admin.csproj -c Release -o ./publish/Babel.Admin`
- `dotnet publish src/Atlas/Atlas.Service/Atlas.Service.csproj -c Release -o ./publish/Atlas.Service`
- `dotnet publish src/Emin/Emin.Service/Emin.Service.csproj -c Release -o ./publish/Emin.Service`

Klienti:

- `dotnet publish src/Caduceus/Caduceus.App/Caduceus.App.csproj -c Release -o ./publish/Caduceus.App`
- `dotnet publish src/Dalu/Dalu.App/Dalu.App.csproj -c Release -o ./publish/Dalu.App`

## 6) Spuštění v produkci

### Linux (systemd) – doporučení

- Vytvořit separátní unit soubor pro každý serverový proces.
- Nastavit:
  - `WorkingDirectory`
  - `Environment=ASPNETCORE_ENVIRONMENT=Production` (pro web)
  - restart policy (`Restart=always`)
  - service user bez root práv

### Windows

- Worker služby provozovat jako Windows Service (nebo přes NSSM).
- Web aplikace hostovat přes IIS + ASP.NET Core Hosting Bundle, nebo jako samostatný Kestrel proces za reverzní proxy.

## 7) Reverzní proxy a TLS

Doporučený princip:

- Publikovat jednu nebo více HTTPS domén.
- Směrovat cesty `/hubs/*`, `/health`, a UI endpointy na interní Kestrel instance.
- Přeposílat `X-Forwarded-*` hlavičky.

## 8) Monitoring a health

- Hub health endpoint: `/health`
- Sledovat:
  - dostupnost hubů
  - latenci SignalR spojení
  - využití RAM/disk bufferu
  - velikost demand cache
  - počet aktivních transferů

## 9) Go-live checklist

- [ ] Všechny URL přepsány z `localhost` na produkční endpointy
- [ ] TLS certifikáty validní a automaticky obnovované
- [ ] LDAP účet a heslo uložené mimo repozitář
- [ ] `AllowedPaths` omezené pouze na potřebné cesty
- [ ] Firewall pravidla ověřena
- [ ] Logování a alerting aktivní
- [ ] Ověřen restart služeb po rebootu
- [ ] Ověřena komunikace Atlas/Emin ↔ Babel.Hub

## 10) Doporučené produkční override hodnoty

Příklady environment variables:

- `Abdul__Hub__Ldap__ServiceAccountDn`
- `Abdul__Hub__Ldap__ServiceAccountPassword`
- `Abdul__Atlas__HubUrl`
- `Abdul__Emin__HubUrl`
- `Abdul__Emin__TransferHubUrl`
- `Abdul__Admin__MonitorHubUrl`

Tím se vyhnete ukládání citlivých produkčních dat do souborů v repozitáři.
