# PathGuard Security
<!--type:page-->
<!--tags:security,paths,pathguard-->
<!--related:Configuration,FilePermissions-->
----

PathGuard is Abdul's 6-step path validation pipeline that protects file servers from unauthorized access.

## The Pipeline

Every file access request on Atlas goes through these steps:

| Step | Name              | What it does                                                   |
|------|-------------------|----------------------------------------------------------------|
| 1    | Canonicalize       | Resolves `..`, `.`, and relative segments via `Path.GetFullPath()` |
| 2    | Symlink check      | Resolves or rejects symlinks based on `FollowSymlinks` setting |
| 3    | Denied paths       | Rejects access to system directories and configured `DeniedPaths` |
| 4    | Allowed paths      | Requires paths to match configured `AllowedPaths` prefixes     |
| 5    | Cross-mount check  | On Linux, blocks access across mount points unless allowed    |
| 6    | Permissions        | Reserved for future permission enforcement                    |

## Denied Paths (Built-in)

- **Linux:** `/bin`, `/sbin`, `/usr`, `/etc`, `/boot`, `/dev`, `/proc`, `/sys`, `/root`, `/var/run`, `/var/log`
- **Windows:** `C:\Windows`, `C:\Program Files`, `C:\ProgramData`, `C:\Users\Administrator`, `C:\$Recycle.Bin`

Additional denied paths can be added via `FileSystem.DeniedPaths` in Atlas configuration.

## Allowed Paths

Configure which directories Atlas exposes in `FileSystem.AllowedPaths`:

```json
"AllowedPaths": [ "/data/projects", "/data/shared" ]
```

If `AllowedPaths` is empty, all paths are allowed (not recommended for production).

## Symlink Protection

When `FollowSymlinks` is `false` (default):
- Any path that is or contains a symlink is **rejected**
- This prevents symlink attacks that could escape allowed directories

When `FollowSymlinks` is `true`:
- Symlinks are resolved to their real targets
- The real target must still pass all pipeline checks