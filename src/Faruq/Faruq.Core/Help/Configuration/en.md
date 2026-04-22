# Configuration
<!--type:page-->
<!--tags:config,settings-->
<!--related:GettingStarted,HubMonitoring,BufferManagement-->
----

Each Abdul component has its own configuration settings in `appsettings.json`.

## Babel Hub

Configuration under `Abdul:Hub` in the Babel Hub `appsettings.json`:

- **Federation** — Inter-hub mesh, peer discovery, heartbeat
- **Buffer** — Hybrid buffer strategy for transfers (Auto, MemoryPipe, DiskPipe, DiskOnly)
- **TransferHub** — SignalR message size, parallel invocation limits
- **MonitorHub** — Event batching, subscriber limits
- **Demand** — On-demand file caching, TTL, auto-retry

## Atlas Service

Configuration under `Abdul:Atlas`:

- **FileSystem** — AllowedPaths, DeniedPaths, symlink handling, cross-mount, file watching
- **Impersonation** — LDAP group proxy mode, default policy
- **Transfer** — Chunk size, compression, concurrency, buffer sizes

## Emin Service

Configuration under `Abdul:Emin`:

- **General** — Drive letter (Windows), mount point (Linux), label, hub URL
- **Cache** — Metadata TTL, content cache size, prefetch settings
- **FileSystem** — Read-only mode, max file size, case sensitivity

See individual component documentation for detailed settings references.