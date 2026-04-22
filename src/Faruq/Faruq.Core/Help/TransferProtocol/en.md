# Transfer Protocol (ATP)
<!--type:page-->
<!--tags:protocol,technical-->
<!--related:FileTransfer,BufferManagement-->
----

ATP (Abdul Transfer Protocol) is the binary chunk-based protocol for file transfers.

## Handshake Phases

### Phase 1: CONNECT

Client sends `ConnectRequest` to `ControlHub.Connect()`:

- `ClientId` — Unique identifier for this client
- `ClientType` — One of: `FileClient`, `UserClient`, `HubNode`
- `Version` — Protocol version (currently "1.0.0")
- `Capabilities` — Transport modes, chunk size, buffer size, compression support

Server responds with `ConnectResponse`:
- `SessionId` — Unique session GUID
- `AssignedMode` — Best available transport mode
- `ChunkSize` — Negotiated chunk size
- `BufferCapacity` — Negotiated buffer capacity
- `HeartbeatIntervalSec` — Heartbeat interval (default: 15s)
- `Compression` — Negotiated compression algorithm

### Phase 2: CAPABILITY TEST

Client sends `ProbeRequest` to `ProbeTransport()`:
- Server measures RTT and estimates throughput
- Returns `ProbeResponse` with `RttMs` and `ThroughputBytesPerSec`

### Phase 3: READY

Client can now initiate transfers and file operations.

## Chunk Format

36-byte header + variable payload:

| Offset | Size | Field            |
|--------|------|------------------|
| 0      | 2    | Magic `0xABD1`   |
| 2      | 16   | TransferId       |
| 18     | 4    | Sequence         |
| 22     | 4    | TotalChunks      |
| 26     | 4    | PayloadLength    |
| 30     | 4    | CRC32            |
| 34     | 1    | Flags            |
| 35     | 1    | Separator (0x00)  |
| 36     | N    | Payload          |

## ChunkFlags

| Bit | Name              |
|-----|-------------------|
| 0   | Compressed        |
| 1   | LastChunk         |
| 2   | RetryMarker       |
| 3   | Encrypted         |
| 4   | EndOfTransfer     |
| 5   | Error             |
| 6   | Reserved          |
| 7   | HasExtendedHeader |

## Sliding Window Protocol

- Default window: 64 chunks of 256 KB each
- Receiver sends `BatchAcknowledgement` with acked range and missing sequences
- Sender retransmits missing chunks with `RetryMarker` flag
- `FreeBufferSlots` in ACK provides flow control feedback
- `BufferLow` event fires when free slots < 25% capacity