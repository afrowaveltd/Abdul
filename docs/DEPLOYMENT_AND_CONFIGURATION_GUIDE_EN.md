# Abdul – Deployment and Production Configuration Guide (EN)

This document describes production deployment and configuration for:

- `Babel.Hub` (.NET 9, ASP.NET Core + SignalR + Blazor server components)
- `Babel.Admin` (.NET 9, Blazor)
- `Atlas.Service` (.NET 9 Worker)
- `Emin.Service` (.NET 9 Worker)
- `Caduceus.App` (desktop client)
- `Dalu.App` (CLI client)

## 1) Prerequisites

- .NET 9 SDK/Runtime on target hosts
- Reverse proxy with TLS (recommended: Nginx / Apache / IIS)
- DNS records for production domains
- Network connectivity across components (Hub ↔ services ↔ clients)
- For LDAP/AD authentication:
  - reachable LDAP server
  - service account credentials
  - correct `SearchBase`

## 2) Recommended production topology

- **Babel.Hub** as the central backend (SignalR hubs + health + Blazor components)
- **Babel.Admin** as a separate admin UI
- **Atlas.Service** close to storage systems
- **Emin.Service** on hosts that mount the virtual filesystem
- **Caduceus.App** and **Dalu.App** as clients

## 3) Project configuration

Configure via:

- `appsettings.json` + `appsettings.Production.json`
- environment variables (`Section__Subsection__Key`)
- secrets stored outside the repository (vault / secret store)

---

### 3.1 Babel.Hub (`src/Babel/Babel.Hub/appsettings.json`)

Key section: `Abdul:Hub`

- `Id`: hub identifier
- `Federation`: multi-hub behavior
- `Buffer`: RAM/disk buffer strategy
- `TransferHub`, `MonitorHub`: SignalR limits
- `Demand`: on-demand cache behavior
- `Ldap`:
  - `Server`, `Port`, `Domain`, `SearchBase`
  - `ServiceAccountDn`, `ServiceAccountPassword` (secrets)
  - `UseTls` (recommended `true` in production)
  - `AdminGroup`, `DefaultPolicy`

Current `Program.cs` URL bindings:

- `http://0.0.0.0:5100`
- `http://0.0.0.0:5101`
- `http://0.0.0.0:5102`
- `http://0.0.0.0:5103`

Mapped endpoints:

- `/hubs/control`
- `/hubs/transfer`
- `/hubs/monitor`
- `/hubs/federation`
- `/health`

> Recommendation: terminate TLS at reverse proxy and expose HTTPS only.

---

### 3.2 Babel.Admin (`src/Babel/Babel.Admin/appsettings.json`)

Key section: `Abdul:Admin`

- `MonitorHubUrl`: monitor hub URL (use production HTTPS URL)

The app uses `UseHttpsRedirection()`, so ensure proxy forwards `X-Forwarded-Proto` correctly.

---

### 3.3 Atlas.Service (`src/Atlas/Atlas.Service/appsettings.json`)

Key section: `Abdul:Atlas`

- `Id`
- `HubUrl` (typically `https://<hub-domain>/hubs/control`)
- `FileSystem`:
  - `AllowedPaths` (must be restricted in production)
  - `DeniedPaths`
  - `AllowCrossMount`, `FollowSymlinks`
  - `MaxFileSize`, `WatchChanges`, `WatchDebounceMs`
- `Impersonation`: `Mode`, `DefaultPolicy`
- `Transfer`: chunk size, compression, concurrency

Detailed reference: `src/Atlas/Atlas.Service/Docs/configuration.md`

---

### 3.4 Emin.Service (`src/Emin/Emin.Service/appsettings.json`)

Key section: `Abdul:Emin`

- `DriveLetter` (Windows), `MountPoint` (Linux)
- `Label`
- `HubUrl`, `TransferHubUrl`
- `Cache` (TTL, limits, prefetch)
- `FileSystem` (`ReadOnly`, `MaxFileSizeMb`, `CaseSensitive`)

Dependencies:

- Windows: Dokany 2.x
- Linux: FUSE 3.x

Detailed reference: `src/Emin/Emin.Service/Docs/configuration.md`

---

### 3.5 Caduceus.App (`src/Caduceus/Caduceus.App/appsettings.json`)

Key section: `Abdul:Caduceus`

- `HubUrl`
- `TransferUrl`

Desktop client reads config from `appsettings.json` next to binaries.

---

### 3.6 Dalu.App (`src/Dalu/Dalu.App/appsettings.json`)

Key section: `Abdul:Dalu`

- `HubUrl`
- `KeyBindings`
- `Theme`
- optional `Username`, `Locale`

`HubUrl` can be overridden by CLI argument at startup.

## 4) Production security baseline

1. Enable TLS everywhere (at least client → proxy).
2. Move sensitive values from `appsettings*.json` to a secret store.
3. Restrict CORS to explicit origins.
4. Open only required firewall ports.
5. Run services under least-privileged dedicated accounts.
6. Enable log rotation and retention.

## 5) Build and publish

From repository root:

- `dotnet restore`
- `dotnet build -c Release`

Publish server components:

- `dotnet publish src/Babel/Babel.Hub/Babel.Hub.csproj -c Release -o ./publish/Babel.Hub`
- `dotnet publish src/Babel/Babel.Admin/Babel.Admin.csproj -c Release -o ./publish/Babel.Admin`
- `dotnet publish src/Atlas/Atlas.Service/Atlas.Service.csproj -c Release -o ./publish/Atlas.Service`
- `dotnet publish src/Emin/Emin.Service/Emin.Service.csproj -c Release -o ./publish/Emin.Service`

Clients:

- `dotnet publish src/Caduceus/Caduceus.App/Caduceus.App.csproj -c Release -o ./publish/Caduceus.App`
- `dotnet publish src/Dalu/Dalu.App/Dalu.App.csproj -c Release -o ./publish/Dalu.App`

## 6) Production runtime

### Linux (systemd) – recommended

- Create a dedicated unit per server process
- Configure:
  - `WorkingDirectory`
  - `Environment=ASPNETCORE_ENVIRONMENT=Production` (web apps)
  - restart policy (`Restart=always`)
  - non-root service user

### Windows

- Run workers as Windows Services (or via NSSM)
- Host web apps via IIS + ASP.NET Core Hosting Bundle, or Kestrel behind reverse proxy

## 7) Reverse proxy and TLS

Recommended pattern:

- Expose one or more HTTPS domains
- Route `/hubs/*`, `/health`, and UI endpoints to internal Kestrel instances
- Forward `X-Forwarded-*` headers

## 8) Monitoring and health

- Hub health endpoint: `/health`
- Monitor:
  - hub availability
  - SignalR latency/connectivity
  - RAM/disk buffer usage
  - demand cache size
  - active transfer count

## 9) Go-live checklist

- [ ] All `localhost` URLs replaced with production endpoints
- [ ] TLS certificates valid and auto-renewed
- [ ] LDAP credentials stored outside repository
- [ ] `AllowedPaths` restricted to required directories
- [ ] Firewall rules validated
- [ ] Logging and alerting enabled
- [ ] Service restart after reboot verified
- [ ] Atlas/Emin ↔ Babel.Hub connectivity verified

## 10) Recommended production overrides

Example environment variables:

- `Abdul__Hub__Ldap__ServiceAccountDn`
- `Abdul__Hub__Ldap__ServiceAccountPassword`
- `Abdul__Atlas__HubUrl`
- `Abdul__Emin__HubUrl`
- `Abdul__Emin__TransferHubUrl`
- `Abdul__Admin__MonitorHubUrl`

This avoids storing sensitive production values in repository files.
