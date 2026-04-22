# Buffer Management
<!--type:page-->
<!--tags:buffer,memory,performance-->
<!--related:FileTransfer,TransferProtocol-->
----

Babel Hub uses a hybrid buffer strategy to manage file transfer data flow.

## Buffer Modes

| Mode         | Condition                                    | Behavior                              |
|--------------|----------------------------------------------|---------------------------------------|
| MemoryPipe   | `fileSize ≤ availableRam × MemoryModeThreshold` | Entire transfer buffered in memory |
| DiskPipe     | File is large but RAM is not critical        | Hybrid: memory window + disk spillover|
| DiskOnly     | `availableRam < CriticalRamMb`              | All buffering via temp files          |

## Sliding Window

Each transfer uses a `SlidingWindowBuffer` with configurable window size (default: 64 chunks, 256 KB each):

- **Window size**: Controls how many chunks are in-flight
- **Free slots**: How many more chunks the receiver can accept
- **BufferLow event**: Fires when free slots drop below 25% capacity
- **Flow control**: The sender checks `FreeBufferSlots` from `BatchAcknowledgement` before sending more

## Configuration

In Babel Hub's `appsettings.json` under `Abdul:Hub:Buffer`:

| Setting                   | Default | Description                            |
|---------------------------|---------|----------------------------------------|
| Strategy                  | Auto    | Auto, MemoryPipe, DiskPipe, or DiskOnly |
| MemoryModeThreshold       | 0.25    | Fraction of RAM for memory mode        |
| CriticalRamMb             | 512     | RAM threshold for DiskOnly mode        |
| MinMemoryBufferChunks     | 4       | Minimum chunks in memory buffer        |
| DefaultWindowChunks       | 64      | Default sliding window size            |
| DiskOnlyWindowChunks      | 4       | Window size in disk-only mode          |
| TempPath                  | ./temp  | Path for disk spillover files          |
| RamMonitorIntervalSec     | 10      | RAM check interval                    |
| GracefulFlushOnCritical   | true    | Attempt graceful flush on critical RAM |

## Auto Mode Logic

When `Strategy` is `Auto`, `BufferManager.DetermineMode()` evaluates:

1. If `availableRam < CriticalRamMb` → **DiskOnly** (safety: preserve system RAM)
2. If `fileSize ≤ availableRam × MemoryModeThreshold` → **MemoryPipe** (fast: small file fits in RAM)
3. Otherwise → **DiskPipe** (hybrid: large file, moderate RAM)