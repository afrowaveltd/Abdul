# Přenosový protokol (ATP)
<!--type:page-->
<!--tags:protocol,technical-->
<!--related:FileTransfer,BufferManagement-->
----

ATP (Abdul Transfer Protocol) je binární chunkový protokol pro přenos souborů.

## Fáze handshake

### Fáze 1: CONNECT

Klient odešle `ConnectRequest` na `ControlHub.Connect()`:

- `ClientId` — Unikátní identifikátor tohoto klienta
- `ClientType` — Jedno z: `FileClient`, `UserClient`, `HubNode`
- `Version` — Verze protokolu (aktuálně "1.0.0")
- `Capabilities` — Transportní režimy, velikost chunku, velikost bufferu, podpora komprese

Server odpoví `ConnectResponse`:
- `SessionId` — Unikátní GUID relace
- `AssignedMode` — Nejlepší dostupný transportní režim
- `ChunkSize` — Vyjednaná velikost chunku
- `BufferCapacity` — Vyjednaná kapacita bufferu
- `HeartbeatIntervalSec` — Interval heartbeat (výchozí: 15s)
- `Compression` — Vyjednaný kompresní algoritmus

### Fáze 2: CAPABILITY TEST

Klient odešle `ProbeRequest` na `ProbeTransport()`:
- Server měří RTT a odhaduje propustnost
- Vrátí `ProbeResponse` s `RttMs` a `ThroughputBytesPerSec`

### Fáze 3: READY

Klient nyní může iniciovat přenosy a operace se soubory.

## Formát chunku

36-bajtová hlavička + variabilní payload:

| Offset | Velikost | Pole            |
|--------|----------|-----------------|
| 0      | 2        | Magic `0xABD1`  |
| 2      | 16       | TransferId      |
| 18     | 4        | Sequence        |
| 22     | 4        | TotalChunks     |
| 26     | 4        | PayloadLength   |
| 30     | 4        | CRC32           |
| 34     | 1        | Flags           |
| 35     | 1        | Separator (0x00) |
| 36     | N        | Payload         |

## ChunkFlags

| Bit | Název              |
|-----|--------------------|
| 0   | Compressed         |
| 1   | LastChunk          |
| 2   | RetryMarker        |
| 3   | Encrypted          |
| 4   | EndOfTransfer      |
| 5   | Error              |
| 6   | Reserved           |
| 7   | HasExtendedHeader  |

## Protokol klouzavého okna

- Výchozí okno: 64 chunků po 256 KB
- Příjemce odesílá `BatchAcknowledgement` s potvrzeným rozsahem a chybějícími sekvencemi
- Odesílatel retransmituje chybějící chunky s příznakem `RetryMarker`
- `FreeBufferSlots` v ACK poskytuje zpětnou vazbu pro řízení toku
- Událost `BufferLow` se spustí když volné sloty < 25% kapacity