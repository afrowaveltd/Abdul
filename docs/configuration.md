# Configuration Reference

## Babel Hub Configuration

Babel Hub reads from `appsettings.json` under the `Abdul:Hub` section.

### appsettings.json Structure

```json
{
  "Abdul": {
    "Hub": {
      "Id": "babel-01",
      "Federation": {
        "Enabled": false,
        "PeerHubs": [],
        "HeartbeatIntervalSec": 60,
        "SyncClientRegistry": true
      },
      "Buffer": {
        "Strategy": "Auto",
        "MemoryModeThreshold": 0.25,
        "CriticalRamMb": 512,
        "MinMemoryBufferChunks": 4,
        "DefaultWindowChunks": 64,
        "DiskOnlyWindowChunks": 4,
        "TempPath": "./temp",
        "RamMonitorIntervalSec": 10,
        "GracefulFlushOnCritical": true
      },
      "TransferHub": {
        "MaxReceiveMessageSize": 1048576,
        "MaximumParallelInvocations": 100
      },
      "MonitorHub": {
        "BufferEventsMs": 100,
        "MaxSubscribers": 50
      },
      "Demand": {
        "CacheDirectory": "./demand-cache",
        "MaxCacheSizeMb": 51200,
        "DefaultTtlMinutes": 60,
        "MaxTtlMinutes": 1440,
        "CleanupIntervalMinutes": 5,
        "DeleteAfterDelivery": true,
        "AutoRetryOnFailure": true,
        "MaxRetries": 3,
        "RetryDelayMinutes": 5
      }
    }
  }
}
```

### Federation Settings

| Key                    | Type     | Default | Description                                  |
|------------------------|----------|---------|----------------------------------------------|
| `Enabled`              | bool     | false   | Enable inter-hub federation                  |
| `PeerHubs`             | string[]| []      | URLs of peer Babel hubs                      |
| `HeartbeatIntervalSec` | int      | 60      | Seconds between federation heartbeats         |
| `SyncClientRegistry`   | bool     | true    | Sync client registries across federated hubs  |

### Buffer Settings

| Key                      | Type   | Default | Description                                       |
|--------------------------|--------|---------|---------------------------------------------------|
| `Strategy`               | string | "Auto"  | Buffer strategy: Auto, MemoryPipe, DiskPipe, DiskOnly |
| `MemoryModeThreshold`    | double | 0.25    | Fraction of available RAM below which memory mode is used |
| `CriticalRamMb`          | long   | 512     | RAM threshold (MB) below which DiskOnly mode activates |
| `MinMemoryBufferChunks`  | int    | 4       | Minimum chunks to keep in memory buffer             |
| `DefaultWindowChunks`    | int    | 64      | Default sliding window size in chunks              |
| `DiskOnlyWindowChunks`   | int    | 4       | Sliding window size when in disk-only mode          |
| `TempPath`               | string | "./temp"| Path for disk spillover temp files                  |
| `RamMonitorIntervalSec`  | int    | 10      | How often to check available RAM                    |
| `GracefulFlushOnCritical`| bool   | true    | Attempt graceful buffer flush when RAM is critical  |

### TransferHub Settings

| Key                          | Type | Default  | Description                            |
|------------------------------|------|----------|----------------------------------------|
| `MaxReceiveMessageSize`      | int  | 1048576  | Maximum SignalR message size in bytes (1 MB) |
| `MaximumParallelInvocations` | int  | 100      | Max concurrent transfer hub invocations  |

### MonitorHub Settings

| Key               | Type | Default | Description                           |
|-------------------|------|---------|---------------------------------------|
| `BufferEventsMs`  | int  | 100     | Batch window for event dispatch (ms)  |
| `MaxSubscribers`  | int  | 50      | Maximum monitor subscribers            |

### Demand Queue Settings

| Key                    | Type   | Default       | Description                              |
|------------------------|--------|---------------|------------------------------------------|
| `CacheDirectory`       | string | "./demand-cache" | Directory for cached demand files     |
| `MaxCacheSizeMb`       | long   | 51200         | Maximum cache size (MB)                  |
| `DefaultTtlMinutes`    | int    | 60            | Default time-to-live for cached items     |
| `MaxTtlMinutes`        | int    | 1440          | Maximum allowed TTL (24 hours)           |
| `CleanupIntervalMinutes`| int   | 5             | How often to clean expired items          |
| `DeleteAfterDelivery`  | bool   | true          | Delete cache file after successful delivery |
| `AutoRetryOnFailure`   | bool   | true          | Auto-retry failed demand requests         |
| `MaxRetries`           | int    | 3             | Maximum retry count per demand item        |
| `RetryDelayMinutes`    | int    | 5             | Delay between retries (minutes)            |

### HTTP Endpoints

Babel Hub listens on ports 5100–5103:

```
http://0.0.0.0:5100  — Primary (SignalR + HTTP)
http://0.0.0.0:5101  — Secondary
http://0.0.0.0:5102  — Tertiary
http://0.0.0.0:5103  — Quaternary
```

Health check: `GET /health`

## Atlas Service Configuration

Atlas reads from `appsettings.json` under `Abdul:Atlas`.

### appsettings.json Structure

```json
{
  "Abdul": {
    "Atlas": {
      "Id": "atlas-01",
      "HubUrl": "https://localhost:5100/hubs/control",
      "FileSystem": {
        "AllowedPaths": [ "/data/projects", "/data/shared" ],
        "DeniedPaths": [],
        "AllowCrossMount": false,
        "FollowSymlinks": false,
        "MaxFileSize": 107374182400,
        "WatchChanges": true,
        "WatchDebounceMs": 500
      },
      "Impersonation": {
        "Mode": "LdapGroupProxy",
        "DefaultPolicy": "DomainUserIsAdmin"
      },
      "Transfer": {
        "DefaultChunkSize": 262144,
        "Compression": {
          "Algorithm": "LZ4",
          "MinSavingsPercent": 10
        },
        "MaxConcurrentTransfers": 10,
        "ReadBufferSize": 4194304
      }
    }
  }
}
```

### General Settings

| Key     | Type   | Default    | Description              |
|---------|--------|------------|--------------------------|
| `Id`    | string | "atlas-01" | Unique Atlas instance ID |
| `HubUrl`| string | —          | Babel Hub control hub URL |

### FileSystem Settings

| Key               | Type     | Default            | Description                           |
|-------------------|----------|--------------------|---------------------------------------|
| `AllowedPaths`    | string[] | []                 | Paths that clients may access         |
| `DeniedPaths`     | string[] | []                 | Paths explicitly denied (overrides)   |
| `AllowCrossMount` | bool     | false              | Allow crossing mount points (Linux)   |
| `FollowSymlinks`  | bool     | false              | Resolve symlinks or reject them       |
| `MaxFileSize`     | long     | 107374182400 (100 GB) | Maximum file size for transfers    |
| `WatchChanges`    | bool     | true               | Watch filesystem for changes          |
| `WatchDebounceMs` | int      | 500                | Debounce interval for file change events |

### Impersonation Settings

| Key             | Type   | Default             | Description                   |
|-----------------|--------|----------------------|-------------------------------|
| `Mode`          | string | "LdapGroupProxy"     | Impersonation mode            |
| `DefaultPolicy` | string| "DomainUserIsAdmin"   | Default permission policy     |

### Transfer Settings

| Key                      | Type | Default  | Description                              |
|--------------------------|------|----------|------------------------------------------|
| `DefaultChunkSize`       | int  | 262144   | Default chunk size in bytes (256 KB)     |
| `Compression:Algorithm`  | string| "LZ4"   | Compression algorithm (None, LZ4, Gzip) |
| `Compression:MinSavingsPercent` | int | 10 | Minimum savings % to keep compressed chunk |
| `MaxConcurrentTransfers`  | int  | 10       | Maximum parallel transfers                |
| `ReadBufferSize`         | int  | 4194304  | File read buffer size (4 MB)              |

## Emin Service Configuration

Emin reads from `appsettings.json` under `Abdul:Emin`.

### appsettings.json Structure

```json
{
  "Abdul": {
    "Emin": {
      "DriveLetter": "Z",
      "MountPoint": "/mnt/abdul",
      "Label": "Abdul Network Storage",
      "HubUrl": "https://localhost:5100/hubs/control",
      "Cache": {
        "MetadataTtlSec": 30,
        "MaxContentCacheMb": 2048,
        "SmallFileThresholdMb": 10,
        "MediumFileThresholdMb": 500,
        "PrefetchEnabled": true,
        "PrefetchSmallFiles": true,
        "PrefetchReadAheadKb": 64
      },
      "FileSystem": {
        "ReadOnly": false,
        "MaxFileSizeMb": 10240,
        "CaseSensitive": false
      }
    }
  }
}
```

### General Settings

| Key          | Type   | Default                  | Description                      |
|--------------|--------|--------------------------|----------------------------------|
| `DriveLetter`| string | "Z"                      | Windows drive letter             |
| `MountPoint` | string | "/mnt/abdul"             | Linux mount point                 |
| `Label`      | string | "Abdul Network Storage"   | Volume label                      |
| `HubUrl`     | string | —                        | Babel Hub control hub URL         |

### Cache Settings

| Key                    | Type | Default | Description                          |
|------------------------|------|---------|--------------------------------------|
| `MetadataTtlSec`       | int  | 30      | Metadata cache TTL in seconds       |
| `MaxContentCacheMb`    | int  | 2048    | Maximum content cache size in MB     |
| `SmallFileThresholdMb` | int  | 10      | Files below this are cached entirely |
| `MediumFileThresholdMb`| int  | 500     | Medium file threshold (MB)           |
| `PrefetchEnabled`      | bool | true    | Enable read-ahead prefetch           |
| `PrefetchSmallFiles`   | bool | true    | Prefetch entire small files           |
| `PrefetchReadAheadKb`  | int  | 64      | Read-ahead chunk size in KB          |

### FileSystem Settings

| Key             | Type | Default | Description                     |
|-----------------|------|---------|---------------------------------|
| `ReadOnly`      | bool | false   | Mount filesystem read-only      |
| `MaxFileSizeMb` | int  | 10240   | Maximum visible file size (MB)  |
| `CaseSensitive` | bool | false   | Case-sensitive file operations   |

## Demand Queue Configuration

Demand Queue is configured under `Abdul:Hub:Demand` in Babel Hub's `appsettings.json`. See the [Babel Hub Demand section](#demand-queue-settings) above for all settings.

## Buffer Strategy Configuration

Buffer strategy is configured under `Abdul:Hub:Buffer` in Babel Hub's `appsettings.json`. The `Strategy` field accepts:

| Value         | Meaning                                    |
|---------------|--------------------------------------------|
| `Auto`        | Automatically select based on RAM and file size |
| `MemoryPipe`  | Always use in-memory buffering              |
| `DiskPipe`    | Always use hybrid memory + disk buffering   |
| `DiskOnly`    | Always use disk-only buffering              |

In `Auto` mode, `BufferManager.DetermineMode()` evaluates:
1. If `availableRam < CriticalRamMb` → `DiskOnly`
2. If `fileSize ≤ availableRam × MemoryModeThreshold` → `MemoryPipe`
3. Otherwise → `DiskPipe`