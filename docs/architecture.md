# Abdul Architecture

## System Overview

Abdul is a 3-tier distributed file transfer system for transferring files between file servers and user workstations through a central broker.

```
┌──────────────┐     ┌──────────────┐     ┌──────────────────────┐
│   Atlas       │     │    Babel      │     │   UserClient trio    │
│  FileClient   │◄───►│     Hub       │◄───►│  Caduceus / Dalu /   │
│  (server)     │     │  (broker)     │     │  Emin                │
└──────────────┘     └──────────────┘     └──────────────────────┘
```

**Tier 1 — Atlas (FileClient):** Runs on file servers. Exposes local filesystems, validates paths through PathGuard, and streams file chunks on demand.

**Tier 2 — Babel (Hub):** Central broker that orchestrates connections, transfers, demand caching, monitoring events, and inter-hub federation via SignalR.

**Tier 3 — UserClient trio:**
- **Caduceus** — GUI file manager (Avalonia)
- **Dalu** — Terminal/TUI file manager (Midnight Commander style)
- **Emin** — Virtual filesystem service that mounts remote files as a local drive (Dokany on Windows, FUSE on Linux)

**Faruq** is the shared core library containing protocol, chunking, security, eventing, localization, and now the help engine.

## Component Names and Acronyms

| Name    | Role                                         | Namespace / Project     |
|---------|----------------------------------------------|--------------------------|
| Atlas   | File server agent                            | `Atlas.Service`         |
| Babel   | Central hub / broker                         | `Babel.Hub`             |
| Caduceus| GUI file manager (Avalonia UI)              | `Caduceus.App`          |
| Dalu    | Terminal UI file manager                     | `Dalu.App`              |
| Emin    | Virtual filesystem daemon                    | `Emin.Service`          |
| Faruq   | Shared core library (protocol, security…)   | `Faruq.Core`            |

## ATP (Abdul Transfer Protocol)

ATP is the binary chunk-based transfer protocol that runs over SignalR transport.

### Chunk Binary Format (36-byte header + payload)

| Offset | Size | Field             |
|--------|------|-------------------|
| 0      | 2    | Magic `0xABD1`   |
| 2      | 16   | TransferId (GUID) |
| 18     | 4    | Sequence (uint32) |
| 22     | 4    | TotalChunks (uint32) |
| 26     | 4    | PayloadLength (uint32) |
| 30     | 4    | CRC32 (uint32)    |
| 34     | 1    | Flags (ChunkFlags) |
| 35     | 1    | Separator `0x00`  |
| 36     | N    | Payload bytes     |

### ChunkFlags Bitfield

| Bit | Name              | Meaning                          |
|-----|-------------------|----------------------------------|
| 0   | Compressed        | Payload is compressed (LZ4/Gzip) |
| 1   | LastChunk         | This is the final chunk          |
| 2   | RetryMarker       | Retransmitted chunk              |
| 3   | Encrypted         | Payload is encrypted             |
| 4   | EndOfTransfer      | Transfer complete sentinel       |
| 5   | Error             | Error indicator                  |
| 6   | Reserved          | For future use                   |
| 7   | HasExtendedHeader | Extended header follows           |

### Handshake

1. **CONNECT** — Client sends `ConnectRequest` (ClientId, ClientType, Capabilities)
2. **CAPABILITY TEST** — Client sends `ProbeRequest`, server responds with `ProbeResponse` (RTT, throughput)
3. **READY** — Server returns `ConnectResponse` with session ID, assigned transport mode, negotiated chunk size and compression

### Sliding Window

The sender maintains a `SlidingWindowBuffer` (default 64 slots, 256 KB per chunk). Chords are sent in sequence; the receiver acknowledges ranges via `BatchAcknowledgement` (AckSequenceStart, AckSequenceEnd, MissingSequences). Missing sequences are retransmitted with `RetryMarker` flag set.

### BatchAcknowledgement Format

| Field              | Type     | Description                       |
|--------------------|----------|-----------------------------------|
| TransferId         | GUID     | Identifies the transfer           |
| AckSequenceStart   | int      | First contiguous acked sequence   |
| AckSequenceEnd     | int      | Last contiguous acked sequence    |
| MissingSequences   | int[]    | Sequences requiring retransmit    |
| FreeBufferSlots    | int      | Receiver's remaining buffer space |

## SignalR Hub Architecture

Babel exposes four independent SignalR hubs:

### ControlHub (`/hubs/control`)
Connection management, client registration, file operations, demand queue, transfer lifecycle.

**Methods:**
- `Connect(ConnectRequest)` → `ConnectResponse`
- `ProbeTransport(ProbeRequest)` → `ProbeResponse`
- `ListDirectory(string path)` → `List<FileEntry>`
- `GetFileInfo(string path)` → `FileEntry?`
- `CreateDirectory(string path)` → `OperationResult`
- `Delete(string path)` → `OperationResult`
- `Move(string fromPath, string toPath)` → `OperationResult`
- `InitiateTransfer(TransferInitRequest)` → `TransferReady`
- `ResumeTransfer(TransferResumeRequest)` → `TransferReady`
- `CancelTransfer(string transferId)`
- `PauseTransfer(string transferId)`
- `RequestFileOnDemand(DemandRequestMessage)` → `DemandItem`
- `GetMyDemandRequests()` → `IEnumerable<DemandItem>`
- `GetPendingDemandRequests()` → `IEnumerable<DemandItem>`
- `CancelDemandRequest(Guid demandId)`
- `OnDemandFileAvailable(DemandStatusMessage)`

**Events:**
- `OnClientConnected(ClientInfo)`
- `OnClientDisconnected(string connectionId)`
- `OnTransferStatusChanged(TransferInfo?)`
- `PrepareOnDemandFile(DemandRequestMessage)`

### TransferHub (`/hubs/transfer`)
Binary chunk streaming.

**Methods:**
- `SendChunk(byte[] chunkData)`
- `ReportBufferStatus(BufferStatus)`
- `BatchAcknowledgement(BatchAcknowledgement)`
- `RequestChunks(string transferId, int startSequence, int count)`

**Events:**
- `ReceiveChunk(byte[] chunkData)`
- `OnBufferStatus(BufferStatus)`
- `ReceiveAcknowledgement(BatchAcknowledgement)`

### MonitorHub (`/hubs/monitor`)
Real-time event streaming with subscription filters.

**Methods:**
- `Subscribe(EventFilter filter)`
- `Unsubscribe()`

**Events (dynamic, prefixed with `On` + EventType):**
- `OnClientConnected`, `OnClientDisconnected`
- `OnTransferInitiated`, `OnTransferResumed`, `OnTransferPaused`, `OnTransferCancelled`
- `OnDemandRequested`, `OnDemandAvailable`, `OnDemandDelivered`, `OnDemandExpired`, `OnDemandFailed`
- `OnBufferStatusChanged`

### FederationHub (`/hubs/federation`)
Inter-hub mesh for multi-site topologies.

**Methods:**
- `RegisterHub(HubInfo)` → `FederationAccept`
- `SyncClientRegistry(List<ClientInfo>)`
- `RequestClientRoute(string clientId)` → `RouteResponse`
- `Heartbeat(string hubId, HubLoadInfo load)`
- `RequestTopology()` → `TopologyMap`

**Events:**
- `OnHubJoined(HubInfo)`
- `OnHubLeft(string hubId, string reason)`

## PathGuard Security

PathGuard is a 6-step validation pipeline that runs on Atlas for every filesystem path before access:

| Step | Name                     | Description                                              |
|------|--------------------------|----------------------------------------------------------|
| 1    | Canonicalize              | `Path.GetFullPath()` to resolve `..` and relative segments |
| 2    | Symlink resolution        | If `FollowSymlinks=true`, resolve; otherwise reject symlinks |
| 3    | Denied paths check        | Reject paths under OS-specific denied dirs (`/bin`, `C:\Windows`, etc.) plus configured `DeniedPaths` |
| 4    | Allowed paths check       | Require paths to start with a configured `AllowedPaths` prefix |
| 5    | Cross-mount check (Linux) | Reject if path is on a different mount than root (unless `AllowCrossMount=true`) |
| 6    | Permissions stub          | Reserved for future permission enforcement               |

Each step emits a `PathGuardEvent` (path, step number, passed/failed, reason).

## Demand Queue

The Demand Queue implements on-demand file caching through Babel Hub.

**Lifecycle:**
1. UserClient sends `DemandRequestMessage` to ControlHub
2. Babel creates `DemandItem` (status: `Requested`)
3. If the FileClient (Atlas) is online, Babel sends `PrepareOnDemandFile` to it
4. Atlas downloads the file and caches it on Babel
5. Atlas reports availability via `OnDemandFileAvailable` → status: `AvailableOnHub`
6. Babel serves the cached file to the requesting client
7. If `DeleteAfterDelivery=true`, the cache entry is cleaned up

**Status flow:** `Requested → PendingAvailability → DownloadingToHub → AvailableOnHub → Delivering → Delivered`

**Failure path:** `Failed` (with `AutoRetryOnFailure` up to `MaxRetries`)

**Expiry:** Each demand item has a TTL (default 60 min). Expired items are cleaned up periodically.

## Hybrid Buffer Strategy

Babel selects between three buffer modes based on available RAM and file size:

| Mode         | Condition                                    | Behavior                              |
|--------------|----------------------------------------------|---------------------------------------|
| `MemoryPipe` | `fileSize ≤ availableRam × MemoryModeThreshold` | Entire transfer buffered in memory    |
| `DiskPipe`   | `fileSize > threshold` but RAM not critical  | Hybrid: memory window + disk spillover|
| `DiskOnly`   | `availableRam < CriticalRamMb`               | All buffering via temp files on disk  |

Configuration: `BufferConfig` controls thresholds (`MemoryModeThreshold`, `CriticalRamMb`, window sizes).

## Localization System

`Faruq.Core.Localization.LocaleManager` provides key-based localization with:
- JSON-based locale files (`{locale}.json`) in a configurable directory
- Default locale fallback (missing keys fall back to default locale)
- `MissingKeyDetected` event for diagnostic tracking
- `DetectMissingKeys()` to find incomplete translations

Supported locales: `en` (default), `cs` (Czech), and extensible via JSON files.

## Event/Monitor System

`Faruq.Core.Eventing.EventAggregator` is a publish/subscribe event bus used across all components:
- Channel-based with batch window (100ms default)
- `EventFilter` supports filtering by Source, EventType, MinimumLevel, TransferIds, ClientIds
- `MonitorEvent` carries EventId, Timestamp, Source, EventType, Level, and a Payload dictionary
- Four levels: `Debug`, `Info`, `Warning`, `Error`
- Babel's `MonitorHub` dispatches filtered events to connected dashboard clients
- `MonitorHub.DispatchEvent()` is called statically for out-of-band event delivery