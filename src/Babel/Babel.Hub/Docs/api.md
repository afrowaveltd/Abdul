# Babel Hub API Reference

SignalR hub methods and events exposed by Babel Hub.

## ControlHub (`/hubs/control`)

The primary hub for client lifecycle, file operations, transfer management, and demand queue.

### Methods

#### `Connect(ConnectRequest)` → `ConnectResponse`

Register a client with the hub. Returns session ID, assigned transport mode, and negotiated parameters.

```json
// Request
{
  "ClientId": "atlas-01",
  "ClientType": "FileClient",     // FileClient | UserClient | HubNode
  "Version": "1.0.0",
  "Capabilities": {
    "TransportModes": ["SignalR", "HttpPost", "WireguardDirect", "HttpLongPoll"],
    "MaxChunkSize": 262144,
    "MaxBufferSize": 16777216,
    "SupportsResume": true,
    "Compression": ["None", "LZ4"]
  }
}

// Response
{
  "SessionId": "guid",
  "AssignedMode": "SignalR",
  "ChunkSize": 262144,
  "BufferCapacity": 16777216,
  "HeartbeatIntervalSec": 15,
  "Compression": "LZ4"
}
```

#### `ProbeTransport(ProbeRequest)` → `ProbeResponse`

Measure RTT and throughput to determine optimal transport.

```json
// Request
{ "ProbeId": "guid", "Timestamp": "2026-04-22T12:00:00Z" }

// Response
{ "ProbeId": "guid", "RttMs": 12.5, "ThroughputBytesPerSec": 50000000 }
```

#### `ListDirectory(string path)` → `List<FileEntry>`

List files and directories at the given path on a connected Atlas.

#### `GetFileInfo(string path)` → `FileEntry?`

Get metadata for a single file or directory.

#### `CreateDirectory(string path)` → `OperationResult`

Create a directory on the Atlas file server.

```json
{ "Success": true, "Error": "", "Path": "/data/projects/new-folder" }
```

#### `Delete(string path)` → `OperationResult`

Delete a file or directory on the Atlas file server.

#### `Move(string fromPath, string toPath)` → `OperationResult`

Move or rename a file or directory.

#### `InitiateTransfer(TransferInitRequest)` → `TransferReady`

Start a new file transfer.

```json
// Request
{
  "TransferId": "guid",
  "Direction": "Download",     // Download | Upload
  "FileClientId": "atlas-01",
  "FilePath": "/data/projects/file.zip",
  "DestinationPath": "/tmp/file.zip",
  "FileSize": 104857600
}

// Response
{
  "TransferId": "guid",
  "FileSize": 104857600,
  "TotalChunks": 400,
  "Hash": "sha256-hash",
  "AvailableChunks": { "Start": 1, "End": 400 }
}
```

#### `ResumeTransfer(TransferResumeRequest)` → `TransferReady`

Resume a previously paused or interrupted transfer.

```json
// Request
{
  "TransferId": "guid",
  "LastAckedChunk": 150,
  "TotalChunks": 400,
  "Hash": "sha256-hash"
}
```

#### `CancelTransfer(string transferId)`

Cancel an active transfer.

#### `PauseTransfer(string transferId)`

Pause an active transfer.

#### `RequestFileOnDemand(DemandRequestMessage)` → `DemandItem`

Request a file to be cached on the hub for on-demand delivery.

```json
// Request
{
  "DemandId": "guid",
  "FilePath": "/data/projects/large-dataset.zip",
  "FileClientId": "atlas-01",
  "TtlMinutes": 60
}

// Response (DemandItem)
{
  "DemandId": "guid",
  "FilePath": "/data/projects/large-dataset.zip",
  "Status": "Requested",
  "RequestedAt": "2026-04-22T12:00:00Z"
}
```

#### `GetMyDemandRequests()` → `IEnumerable<DemandItem>`

Get all demand requests made by the current client.

#### `GetPendingDemandRequests()` → `IEnumerable<DemandItem>`

Get pending demand requests for the calling FileClient.

#### `CancelDemandRequest(Guid demandId)`

Cancel a pending demand request.

#### `OnDemandFileAvailable(DemandStatusMessage)`

Atlas calls this to report that a demanded file has been cached on the hub.

```json
{
  "DemandId": "guid",
  "Status": "AvailableOnHub",
  "CachedFilePath": "/demand-cache/guid_filename",
  "FileSize": 104857600,
  "ExpiresAt": "2026-04-22T13:00:00Z"
}
```

### Events

| Event                      | Parameter Type     | Description                          |
|----------------------------|--------------------|--------------------------------------|
| `OnClientConnected`        | `ClientInfo`       | Broadcast when any client connects   |
| `OnClientDisconnected`     | `string`           | Connection ID of disconnected client |
| `OnTransferStatusChanged`  | `TransferInfo?`    | Transfer lifecycle updates           |
| `PrepareOnDemandFile`      | `DemandRequestMessage` | Sent to Atlas when a demand is made |

---

## TransferHub (`/hubs/transfer`)

Handles binary chunk streaming during file transfers.

### Methods

#### `SendChunk(byte[] chunkData)`

Send a single ATP chunk (36-byte header + payload). The chunk is forwarded to all connections in the transfer group.

#### `ReportBufferStatus(BufferStatus)`

Report current buffer status to the transfer group.

```json
{
  "TransferId": "guid",
  "FreeSlots": 60,
  "UsedSlots": 4,
  "MemoryUsageBytes": 1048576
}
```

#### `BatchAcknowledgement(BatchAcknowledgement)`

Acknowledge received chunks and report missing sequences.

#### `RequestChunks(string transferId, int startSequence, int count)`

Request retransmission of specific chunk ranges.

### Events

| Event                    | Parameter Type          | Description                |
|--------------------------|-------------------------|----------------------------|
| `ReceiveChunk`           | `byte[]`                | Incoming ATP chunk data    |
| `OnBufferStatus`         | `BufferStatus`          | Buffer status update        |
| `ReceiveAcknowledgement` | `BatchAcknowledgement`  | Batch ACK for flow control  |

---

## MonitorHub (`/hubs/monitor`)

Real-time event streaming with subscription filters.

### Methods

#### `Subscribe(EventFilter filter)`

Subscribe to monitor events with a filter.

```json
{
  "Sources": ["TransferOrchestrator", "DemandQueue"],
  "EventTypes": ["TransferInitiated", "DemandRequested"],
  "TransferIds": ["guid1", "guid2"],
  "MinimumLevel": "Info",
  "ClientIds": ["atlas-01"]
}
```

All filter fields are optional. Null or empty arrays match everything.

#### `Unsubscribe()`

Remove the current connection's event filter. No more events will be sent.

### Events

All events are dispatched dynamically as `On{EventType}` with a `MonitorEvent` payload:

```json
{
  "EventId": "guid",
  "Timestamp": "2026-04-22T12:00:00Z",
  "Source": "TransferOrchestrator",
  "EventType": "TransferInitiated",
  "Level": "Info",
  "Payload": {
    "TransferId": "guid",
    "SourceClientId": "atlas-01",
    "FileSize": "104857600"
  }
}
```

#### Event Catalog

| Source                  | EventType               | Level   | Payload Keys                                  |
|-------------------------|-------------------------|---------|------------------------------------------------|
| ClientRegistry          | ClientConnected         | Info    | ClientId, ClientType, IpAddress               |
| ClientRegistry          | ClientDisconnected      | Info    | ClientId                                       |
| TransferOrchestrator    | TransferInitiated       | Info    | TransferId, SourceClientId, DestinationClientId, FileSize |
| TransferOrchestrator    | TransferResumed         | Info    | TransferId                                     |
| TransferOrchestrator    | TransferPaused          | Info    | TransferId                                     |
| TransferOrchestrator    | TransferCancelled       | Info    | TransferId                                     |
| DemandQueue             | DemandRequested         | Info    | DemandId, FilePath, Status, FileClientId, RequesterClientId |
| DemandQueue             | DemandRequestedOffline  | Info    | DemandId, FilePath, Status                     |
| DemandQueue             | DemandAvailable         | Info    | DemandId, FilePath, Status, FileClientId       |
| DemandQueue             | DemandDelivered         | Info    | DemandId, FilePath, Status                     |
| DemandQueue             | DemandExpired           | Info    | DemandId, FilePath, Status                     |
| DemandQueue             | DemandCancelled         | Info    | DemandId, FilePath, Status                    |
| DemandQueue             | DemandFailed            | Info    | DemandId, FilePath, Status                     |
| DemandQueue             | DemandRetrying          | Info    | DemandId, FilePath, Status                     |
| AtlasWorker             | Starting                | Info    | —                                              |
| AtlasWorker             | Started                 | Info    | —                                              |
| AtlasWorker             | Stopping                | Info    | —                                              |
| AtlasWorker             | Stopped                 | Info    | —                                              |
| AtlasWorker             | FatalError              | Error   | Error                                          |

**Level values:** `Debug`, `Info`, `Warning`, `Error`

---

## FederationHub (`/hubs/federation`)

Manages inter-hub mesh for multi-site topologies.

### Methods

#### `RegisterHub(HubInfo)` → `FederationAccept`

Register a hub with the federation mesh.

```json
// Request
{
  "HubId": "babel-west-01",
  "Endpoint": "https://hub-west.example.com:5100",
  "Region": "us-west",
  "ConnectedAt": "2026-04-22T12:00:00Z"
}

// Response
{
  "HubId": "babel-west-01",
  "Accepted": true,
  "Reason": "Welcome to the federation",
  "KnownHubs": [ ... ]
}
```

#### `SyncClientRegistry(List<ClientInfo>)`

Synchronize the client registry across federated hubs.

#### `RequestClientRoute(string clientId)` → `RouteResponse`

Find which hub a client is connected to.

```json
// Response
{
  "HubId": "babel-west-01",
  "Endpoint": "https://hub-west.example.com:5100",
  "Found": true
}
```

#### `Heartbeat(string hubId, HubLoadInfo load)`

Send periodic load information.

```json
{
  "ActiveConnections": 42,
  "ActiveTransfers": 5,
  "CpuUsagePercent": 35.2,
  "AvailableRamMb": 8192
}
```

#### `RequestTopology()` → `TopologyMap`

Get the current federation topology.

```json
{
  "Hubs": [ ... ],
  "Links": [ { "From": "babel-01", "To": "babel-west-01" }, ... ],
  "GeneratedAt": "2026-04-22T12:00:00Z"
}
```

### Events

| Event         | Parameters                  | Description                    |
|---------------|-----------------------------|--------------------------------|
| `OnHubJoined` | `HubInfo`                   | New hub joined the federation  |
| `OnHubLeft`   | `string hubId, string reason` | Hub left the federation       |