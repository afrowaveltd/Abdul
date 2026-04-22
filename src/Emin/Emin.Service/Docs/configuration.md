# Emin Service Configuration

Emin mounts remote files as a local virtual filesystem using Dokany (Windows) or FUSE (Linux).

## Configuration Path

Emin reads from `appsettings.json` under the `Abdul:Emin` section. In code, this maps to `Emin.Service.EminConfig`.

## Settings Reference

### General

| Key           | Type   | Default                  | Description                            |
|---------------|--------|--------------------------|----------------------------------------|
| `DriveLetter` | string | "Z"                      | Windows drive letter for the VFS mount |
| `MountPoint`  | string | "/mnt/abdul"             | Linux mount point for the VFS         |
| `Label`       | string | "Abdul Network Storage"  | Volume label shown in file manager     |
| `HubUrl`      | string | —                        | Full URL of the Babel Hub control hub   |

On Windows, Emin mounts as `Z:\` (or configured letter). On Linux, it mounts at `/mnt/abdul` (or configured path).

### Cache Settings

Emin uses a tiered cache system to minimize network round-trips.

| Key                    | Type | Default | Description                              |
|------------------------|------|---------|------------------------------------------|
| `MetadataTtlSec`       | int  | 30      | Time-to-live for directory listing and file metadata cache (seconds). After TTL expires, fresh data is fetched from the hub. |
| `MaxContentCacheMb`    | int  | 2048    | Maximum size of the content cache in MB. When exceeded, least-recently-used files are evicted. |
| `SmallFileThresholdMb` | int  | 10      | Files smaller than this threshold are cached entirely when first accessed. |
| `MediumFileThresholdMb`| int  | 500     | Medium-sized files use read-ahead prefetching in chunks. |
| `PrefetchEnabled`      | bool | true    | Enable read-ahead prefetching for sequential file access. |
| `PrefetchSmallFiles`   | bool | true    | When enabled, small files below `SmallFileThresholdMb` are fully prefetched on first access. |
| `PrefetchReadAheadKb`  | int  | 64      | Size of read-ahead prefetch chunks in KB. |

### Cache Strategy

| File Size | Strategy |
|-----------|----------|
| < SmallFileThresholdMb | Full file cached on first access |
| SmallFileThresholdMb – MediumFileThresholdMb | Read-ahead prefetching in PrefetchReadAheadKb chunks |
| > MediumFileThresholdMb | On-demand chunk retrieval with no prefetching |

Metadata (directory listings, file attributes) is cached separately with a TTL of `MetadataTtlSec` seconds.

### FileSystem Settings

| Key             | Type | Default | Description                          |
|-----------------|------|---------|--------------------------------------|
| `ReadOnly`      | bool | false   | Mount the virtual filesystem as read-only. Write operations return `EROFS`. |
| `MaxFileSizeMb` | int  | 10240   | Maximum file size visible through the VFS (10 GB default). Larger files are reported but cannot be fully read. |
| `CaseSensitive` | bool | false   | Case-sensitive file path matching. On Windows, this should be `false`. On Linux, `true` may be preferred. |

### VFS Providers

Emin automatically selects the appropriate VFS provider based on the operating system:

- **Windows:** `DokanyVfsProvider` — Uses Dokany library to create a virtual drive
- **Linux:** `FuseVfsProvider` — Uses FUSE to create a mount point

The `IVfsProvider` interface exposes `MountAsync()` and `UnmountAsync()` methods. `VfsOperations` handles file system callbacks (read, write, list, etc.) using the cache layer.

## Example Configuration

```json
{
  "Abdul": {
    "Emin": {
      "DriveLetter": "Z",
      "MountPoint": "/mnt/abdul",
      "Label": "Abdul Network Storage",
      "HubUrl": "https://babel-hub.example.com:5100/hubs/control",
      "Cache": {
        "MetadataTtlSec": 30,
        "MaxContentCacheMb": 4096,
        "SmallFileThresholdMb": 10,
        "MediumFileThresholdMb": 500,
        "PrefetchEnabled": true,
        "PrefetchSmallFiles": true,
        "PrefetchReadAheadKb": 128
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

## Dependencies

### Windows (Dokany)
- Install Dokany library from https://dokan-dev.github.io/
- The `DokanyVfsProvider` requires Dokany version 2.x

### Linux (FUSE)
- Install FUSE development headers: `sudo apt install libfuse-dev`
- The `FuseVfsProvider` requires FUSE 3.x
- Ensure the user has permissions to mount FUSE filesystems (membership in `fuse` group)