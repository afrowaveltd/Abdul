# Atlas Service Configuration

Atlas is the file server agent that connects to Babel Hub and exposes local filesystems to remote clients.

## Configuration Path

Atlas reads from `appsettings.json` under the `Abdul:Atlas` section. In code, this maps to `Atlas.Config.AtlasConfig`.

## Settings Reference

### General

| Key     | Type   | Default    | Description                  |
|---------|--------|------------|------------------------------|
| `Id`    | string | "atlas-01" | Unique identifier for this Atlas instance |
| `HubUrl`| string | —          | Full URL of the Babel Hub control hub endpoint (e.g., `https://hub-server:5100/hubs/control`) |

### FileSystem

These settings control which paths Atlas exposes and how they are sandboxed.

| Key               | Type     | Default            | Description                            |
|-------------------|----------|--------------------|----------------------------------------|
| `AllowedPaths`    | string[] | []                 | List of path prefixes that clients can access. If empty, all paths are allowed (not recommended for production). |
| `DeniedPaths`     | string[] | []                 | Path prefixes explicitly denied, overriding AllowedPaths. System paths (`/bin`, `/usr`, `C:\Windows`, etc.) are always denied. |
| `AllowCrossMount` | bool     | false              | Allow access across mount points (Linux only). If false, clients can only access the same mount as the Atlas process. |
| `FollowSymlinks`  | bool     | false              | If true, symlinks are resolved to their targets. If false, paths containing symlinks are rejected. |
| `MaxFileSize`     | long     | 107374182400       | Maximum file size for transfers (default: 100 GB). Files exceeding this size are rejected. |
| `WatchChanges`    | bool     | true               | Enable filesystem change notifications. Atlas monitors AllowedPaths for creates, modifications, deletes, and renames. |
| `WatchDebounceMs` | int      | 500                | Debounce interval in milliseconds for filesystem change events. |

### AllowedPaths Examples

```json
"AllowedPaths": [ "/data/projects", "/data/shared", "/home/abdul/files" ]
```

On Windows:
```json
"AllowedPaths": [ "D:\\Projects", "E:\\Shared" ]
```

### DeniedPaths

User-specified denied paths are checked in addition to the built-in system paths. Built-in denied paths:

- **Linux:** `/bin`, `/sbin`, `/usr`, `/etc`, `/boot`, `/dev`, `/proc`, `/sys`, `/root`, `/var/run`, `/var/log`
- **Windows:** `C:\Windows`, `C:\Program Files`, `C:\ProgramData`, `C:\Users\Administrator`, `C:\$Recycle.Bin`

### Impersonation

| Key             | Type   | Default             | Description                   |
|-----------------|--------|----------------------|-------------------------------|
| `Mode`          | string | "LdapGroupProxy"     | Impersonation mode. Options: `LdapGroupProxy`, `None` |
| `DefaultPolicy` | string| "DomainUserIsAdmin"   | Default permission policy when impersonation cannot determine access |

Impersonation modes:
- **LdapGroupProxy**: Atlas proxies file operations using the connecting user's AD group memberships from Samba AD DC
- **None**: No impersonation; Atlas runs with its own process permissions

### Transfer

| Key                          | Type | Default  | Description                              |
|------------------------------|------|----------|------------------------------------------|
| `DefaultChunkSize`           | int  | 262144   | Chunk size in bytes (default: 256 KB). Must be between 64 KB and 1 MB. |
| `Compression:Algorithm`      | string| "LZ4"   | Compression algorithm: `None`, `LZ4`, `Gzip` |
| `Compression:MinSavingsPercent` | int | 10      | Minimum compression ratio to keep a compressed chunk. If savings < 10%, the original uncompressed chunk is sent. |
| `MaxConcurrentTransfers`    | int  | 10       | Maximum number of simultaneous file transfers |
| `ReadBufferSize`             | int  | 4194304  | File read buffer size in bytes (default: 4 MB) |

## PathGuard Pipeline

Every file access request goes through the 6-step PathGuard pipeline:

1. **Canonicalize** — `Path.GetFullPath()` resolves `..`, `.`, and relative segments
2. **Symlink resolution** — Resolve or reject based on `FollowSymlinks` setting
3. **Denied paths** — Check against system denied paths + configured `DeniedPaths`
4. **Allowed paths** — Verify path starts with a configured `AllowedPaths` prefix
5. **Cross-mount check** — On Linux, verify path is on the same mount unless `AllowCrossMount=true`
6. **Permissions stub** — Reserved for future permission enforcement

Failed steps return a `PathGuardResult` with `IsValid=false`, `DenialReason`, and `FailedStep`.

## Example Configuration

```json
{
  "Abdul": {
    "Atlas": {
      "Id": "atlas-prod-01",
      "HubUrl": "https://babel-hub.example.com:5100/hubs/control",
      "FileSystem": {
        "AllowedPaths": [ "/srv/data/projects", "/srv/data/shared" ],
        "DeniedPaths": [ "/srv/data/projects/archive" ],
        "AllowCrossMount": false,
        "FollowSymlinks": false,
        "MaxFileSize": 53687091200,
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