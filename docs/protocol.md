# ATP Protocol Specification

Abdul Transfer Protocol (ATP) is the binary chunk-based protocol used for file transfers between Atlas, Babel, and the UserClient trio.

## Handshake

The handshake has three phases before file transfer begins.

### Phase 1: CONNECT

The client sends a `ConnectRequest` to `ControlHub.Connect()`:

```json
{
  "ClientId": "atlas-01",
  "ClientType": "FileClient",
  "Version": "1.0.0",
  "Capabilities": {
    "TransportModes": ["SignalR", "HttpPost", "WireguardDirect", "HttpLongPoll"],
    "MaxChunkSize": 262144,
    "MaxBufferSize": 16777216,
    "SupportsResume": true,
    "Compression": ["None", "LZ4"]
  }
}
```

The server responds with `ConnectResponse`:

```json
{
  "SessionId": "guid",
  "AssignedMode": "SignalR",
  "ChunkSize": 262144,
  "BufferCapacity": 16777216,
  "HeartbeatIntervalSec": 15,
  "Compression": "LZ4"
}
```

**ClientType enum values:** `FileClient`, `UserClient`, `HubNode`

**AssignedMode enum values:** `SignalR`, `HttpPost`, `WireguardDirect`, `HttpLongPoll`

### Phase 2: CAPABILITY TEST

The client sends a `ProbeRequest`:

```json
{
  "ProbeId": "guid",
  "Timestamp": "2026-04-22T12:00:00Z"
}
```

The server responds with `ProbeResponse`:

```json
{
  "ProbeId": "guid",
  "RttMs": 12.5,
  "ThroughputBytesPerSec": 50000000
}
```

### Phase 3: READY

After capability negotiation, the client can initiate transfers.

## Chunk Binary Format

Each chunk is a 36-byte header followed by a variable-length payload.

### Header Layout (byte-by-byte)

| Offset | Length | Field            | Type       | Description                          |
|--------|--------|------------------|------------|--------------------------------------|
| 0      | 2      | Magic            | byte[2]    | Always `0xAB 0xD1`                  |
| 2      | 16     | TransferId       | GUID       | Unique transfer identifier            |
| 18     | 4      | Sequence         | uint32 LE  | Chunk sequence number (1-based)      |
| 22     | 4      | TotalChunks      | uint32 LE  | Total number of chunks in transfer     |
| 26     | 4      | PayloadLength    | uint32 LE  | Length of the payload following header |
| 30     | 4      | CRC32            | uint32 LE  | CRC32 hash of the payload             |
| 34     | 1      | Flags            | ChunkFlags | Bitfield flags (see below)            |
| 35     | 1      | Separator        | byte       | Always `0x00`                        |

**Total header size: 36 bytes**

### Payload

The payload starts at offset 36 and has length `PayloadLength`. The CRC32 covers only the payload bytes (not the header).

### ChunkFlags Bitfield

| Bit | Mask   | Name              | Description                            |
|-----|--------|-------------------|----------------------------------------|
| 0   | 0x01   | Compressed        | Payload is compressed (LZ4 or Gzip)    |
| 1   | 0x02   | LastChunk         | This is the final chunk of the transfer |
| 2   | 0x04   | RetryMarker       | This chunk was retransmitted            |
| 3   | 0x08   | Encrypted         | Payload is encrypted                   |
| 4   | 0x10   | EndOfTransfer      | Transfer complete sentinel             |
| 5   | 0x20   | Error             | Error indicator                         |
| 6   | 0x40   | Reserved          | Reserved for future use                 |
| 7   | 0x80   | HasExtendedHeader  | Extended header follows base header    |

## BatchAcknowledgement Format

After receiving a batch of chunks, the receiver sends a `BatchAcknowledgement`:

```json
{
  "TransferId": "guid",
  "AckSequenceStart": 1,
  "AckSequenceEnd": 64,
  "MissingSequences": [12, 45],
  "FreeBufferSlots": 60
}
```

| Field              | Type   | Description                                    |
|--------------------|--------|------------------------------------------------|
| `TransferId`       | GUID   | Identifies the transfer                        |
| `AckSequenceStart` | int    | First contiguous sequence number acknowledged   |
| `AckSequenceEnd`   | int    | Last contiguous sequence number acknowledged    |
| `MissingSequences` | int[]  | Sequence numbers that need retransmission      |
| `FreeBufferSlots`  | int    | How many more chunks the receiver can buffer   |

The sender uses `FreeBufferSlots` to implement flow control. When the buffer is low (< 25% capacity), `SlidingWindowBuffer.BufferLow` fires to pause sending.

## SignalR Message Types

### ControlHub (`/hubs/control`)

**Hub Methods (client → server):**

| Method                      | Parameter Type           | Return Type              |
|-----------------------------|--------------------------|--------------------------|
| `Connect`                   | `ConnectRequest`         | `ConnectResponse`        |
| `ProbeTransport`            | `ProbeRequest`           | `ProbeResponse`           |
| `ListDirectory`             | `string path`            | `List<FileEntry>`        |
| `GetFileInfo`               | `string path`            | `FileEntry?`             |
| `CreateDirectory`           | `string path`            | `OperationResult`        |
| `Delete`                    | `string path`            | `OperationResult`        |
| `Move`                      | `string, string`         | `OperationResult`        |
| `InitiateTransfer`          | `TransferInitRequest`    | `TransferReady`          |
| `ResumeTransfer`            | `TransferResumeRequest`  | `TransferReady`          |
| `CancelTransfer`            | `string transferId`      | void                     |
| `PauseTransfer`             | `string transferId`      | void                     |
| `RequestFileOnDemand`       | `DemandRequestMessage`    | `DemandItem`            |
| `GetMyDemandRequests`       | —                        | `IEnumerable<DemandItem>`|
| `GetPendingDemandRequests`  | —                        | `IEnumerable<DemandItem>`|
| `CancelDemandRequest`       | `Guid demandId`          | void                     |
| `OnDemandFileAvailable`     | `DemandStatusMessage`    | void                     |

**Server Events (server → client):**

| Event                    | Parameter Type     |
|--------------------------|--------------------|
| `OnClientConnected`      | `ClientInfo`       |
| `OnClientDisconnected`   | `string`           |
| `OnTransferStatusChanged`| `TransferInfo?`    |
| `PrepareOnDemandFile`   | `DemandRequestMessage` |

### TransferHub (`/hubs/transfer`)

**Hub Methods:**

| Method                  | Parameter Type           | Return Type |
|-------------------------|--------------------------|-------------|
| `SendChunk`             | `byte[] chunkData`      | void        |
| `ReportBufferStatus`    | `BufferStatus`           | void        |
| `BatchAcknowledgement`  | `BatchAcknowledgement`  | void        |
| `RequestChunks`         | `string, int, int`      | void        |

**Server Events:**

| Event                   | Parameter Type          |
|-------------------------|-------------------------|
| `ReceiveChunk`          | `byte[]`                |
| `OnBufferStatus`        | `BufferStatus`          |
| `ReceiveAcknowledgement`| `BatchAcknowledgement`  |

### MonitorHub (`/hubs/monitor`)

**Hub Methods:**

| Method        | Parameter Type | Return Type |
|---------------|----------------|-------------|
| `Subscribe`   | `EventFilter`  | void        |
| `Unsubscribe` | —              | void        |

**Server Events (dynamically dispatched as `On{EventType}`):**

| Event                    | Payload Keys                                          |
|--------------------------|-------------------------------------------------------|
| `OnClientConnected`      | ClientId, ClientType, IpAddress                       |
| `OnClientDisconnected`   | ClientId                                              |
| `OnTransferInitiated`    | TransferId, SourceClientId, DestinationClientId, FileSize |
| `OnTransferResumed`      | TransferId                                            |
| `OnTransferPaused`       | TransferId                                            |
| `OnTransferCancelled`    | TransferId                                            |
| `OnDemandRequested`     | DemandId, FilePath, Status, FileClientId, RequesterClientId |
| `OnDemandAvailable`     | DemandId, FilePath, Status, FileClientId              |
| `OnDemandDelivered`     | DemandId, FilePath, Status                            |
| `OnDemandExpired`       | DemandId, FilePath, Status                            |
| `OnDemandFailed`        | DemandId, FilePath, Status, ErrorMessage              |

### FederationHub (`/hubs/federation`)

**Hub Methods:**

| Method               | Parameter Type           | Return Type       |
|----------------------|--------------------------|-------------------|
| `RegisterHub`        | `HubInfo`                | `FederationAccept`|
| `SyncClientRegistry` | `List<ClientInfo>`       | void              |
| `RequestClientRoute` | `string clientId`         | `RouteResponse`   |
| `Heartbeat`          | `string hubId, HubLoadInfo load` | void      |
| `RequestTopology`    | —                         | `TopologyMap`     |

**Server Events:**

| Event         | Parameter Type       |
|---------------|----------------------|
| `OnHubJoined` | `HubInfo`            |
| `OnHubLeft`   | `string, string`     |

## Fallback Transport Priorities

When establishing a connection, clients negotiate transport mode based on their `Capabilities.TransportModes`. The priority order is:

1. **SignalR** (WebSocket) — Default, lowest latency, full duplex
2. **HttpPost** — Fallback for restricted networks
3. **WireguardDirect** — Direct peer-to-peer via Wireguard tunnel
4. **HttpLongPoll** — Last resort, highest latency

The server assigns the best available mode in `ConnectResponse.AssignedMode`.