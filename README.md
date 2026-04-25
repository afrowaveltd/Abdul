# Abdul — Afrowave Binary Data Universal Link

**ABDUL** stands for **Afrowave Binary Data Universal Link** — a cross-network file access platform built for communities that deserve quality tools. It enables seamless file access across firewalled, proxied, and restricted networks using real-time SignalR transport, chunked data pipelines, and on-demand delivery.

## Vision

Too many communities — schools behind NAT, offices behind corporate proxies, clinics on satellite links — are locked out of simple file sharing. Abdul changes that. No VPN required. No open ports. Just a hub that brokers connections, clients that mount virtual drives, and a protocol that gets files through.

## Architecture

Abdul is composed of six components, each with its own name and purpose:

| Component | Acronym | Role |
|-----------|---------|------|
| **Atlas** | Afrowave Transport Layer Application Station | CLI configuration and service management daemon |
| **Babel** | Broker And Balancer Engine Layer | SignalR hub server — the central broker for all client connections |
| **Caduceus** | Client App Dual User Console Environment Unified Shell | Avalonia-based dual-panel file manager GUI (like Total Commander, but cross-platform) |
| **Dalu** | Direct Access Local Unit | Spectre.Console TUI file manager (Midnight Commander style, for terminals) |
| **Emin** | Embedded Mount Interface Node | Virtual filesystem driver (Dokany on Windows, FUSE on Linux) that mounts remote storage as a local drive |
| **Faruq** | Framework And Reusable Utilities Qore | Shared core library with models, protocol, security, eventing, localization, and ViewModels |

### Data Flow

```
[Caduceus/Dalu] ──SignalR──▶ [Babel Hub] ◀──SignalR── [Emin (VFS)]
                                  │
                            [Demand Cache]
                                  │
                            [Atlas Config]
```

1. **Emin** mounts a virtual drive on the client machine
2. **Caduceus** or **Dalu** connects to **Babel** hub and browses files
3. When a file is opened from the virtual drive, **Emin** requests it on demand through Babel
4. **Babel** routes the demand to the file-holding client, which uploads chunks through the chunk pipeline
5. Data flows with LZ4 compression, CRC verification, and PathGuard security validation

## Key Features

- **SignalR Transport** — Real-time bidirectional communication; works through proxies and firewalls
- **Chunk Pipeline** — Files split into chunks with LZ4 compression, CRC-32 validation, and configurable retry
- **PathGuard Security** — Path validation stops traversal attacks; cross-mount access controlled per client
- **Hybrid Buffer** — Small files cached in memory, large files streamed to disk; adaptive thresholds
- **Adaptive Transport** — Automatic compression/encryption negotiation based on connection quality
- **Demand Queue** — On-demand file delivery; files fetched only when accessed, not synced in bulk
- **Multi-UI** — Dual-panel desktop (Caduceus), web browser (Dalu), or transparent VFS mount (Emin)

## Tech Stack

- **.NET 10** across all components
- **SignalR** for real-time hub communication
- **Avalonia** for Caduceus cross-platform desktop UI
- **Spectre.Console** for Dalu TUI
- **Blazor Server** for Babel admin dashboard
- **Dokany** (Windows) / **FUSE** (Linux) for Emin virtual filesystem
- **LZ4** compression via K4os.Compression.LZ4
- **System.IO.Hashing** for CRC-32 validation

## Project Structure

```
Abdul/
├── Directory.Build.props          # Shared build properties
├── Abdul.slnx                     # Solution file
├── src/
│   ├── Atlas/                     # CLI config daemon
│   │   ├── Atlas.Config/
│   │   └── Atlas.Service/
│   ├── Babel/                     # Hub server
│   │   ├── Babel.Hub/             # SignalR hub + admin dashboard
│   │   └── Babel.Admin/           # Hub management console
│   ├── Caduceus/                  # Desktop file manager
│   │   └── Caduceus.App/          # Avalonia dual-panel UI
│   ├── Dalu/                      # Web file manager
│   │   └── Dalu.App/              # Blazor Server app
│   ├── Emin/                      # Virtual filesystem
│   │   └── Emin.Service/          # VFS worker service
│   └── Faruq/                     # Shared framework
│       ├── Faruq.Core/            # Models, protocol, security, eventing, localization
│       └── Faruq.ViewModels/      # MVVM ViewModels shared by Caduceus and Dalu
├── tests/
│   └── ...                         # Test projects
└── docs/                           # Documentation
```

## Build

```bash
dotnet build Abdul.slnx
```

### Run individual components

```bash
# Babel hub server
dotnet run --project src/Babel/Babel.Hub

# Emin VFS service
dotnet run --project src/Emin/Emin.Service

# Caduceus desktop file manager
dotnet run --project src/Caduceus/Caduceus.App

# Dalu web file manager
dotnet run --project src/Dalu/Dalu.App

# Atlas config daemon
dotnet run --project src/Atlas/Atlas.Service
```

## License

TBD — Afrowave Community License
