# Virtual Disk (Emin)
<!--type:contextual-->
<!--tags:emin,vfs,mount-->
<!--related:Configuration,GettingStarted-->
----

Emin mounts remote files as a local virtual filesystem, making network files appear as a local drive.

## How It Works

Emin provides a virtual filesystem (VFS) that appears as:
- **Windows**: A drive letter (default: `Z:`) using Dokany
- **Linux**: A mount point (default: `/mnt/abdul`) using FUSE

All file operations go through the VFS provider, which fetches data from Babel Hub on demand.

## Mounting

Emin automatically mounts at startup based on configuration:

```
Windows: Z:\ → Babel Hub → Atlas file servers
Linux: /mnt/abdul/ → Babel Hub → Atlas file servers
```

## Cache Tiers

| File Size | Strategy |
|-----------|----------|
| Small (< 10 MB) | Cached entirely on first access |
| Medium (10–500 MB) | Read-ahead prefetching in 64 KB chunks |
| Large (> 500 MB) | On-demand chunk retrieval, no prefetching |

Metadata (directory listings, attributes) is cached for 30 seconds by default.

## Configuration

Key settings in `Abdul:Emin` section:
- `DriveLetter` / `MountPoint` — Where to mount
- `Cache.MaxContentCacheMb` — Total cache size (default: 2048 MB)
- `Cache.PrefetchEnabled` — Enable read-ahead prefetching
- `FileSystem.ReadOnly` — Mount as read-only