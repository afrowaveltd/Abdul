# Deployment Guide

## Prerequisites

- **.NET 9 SDK** (9.0.100 or later)
- **Operating System:** Windows Server 2019+, Linux (Ubuntu 20.04+, Debian 11+, or compatible)
- **Network:** All components must reach Babel Hub over HTTP/WebSocket

### Platform-Specific Requirements

**Emin (VFS):**
- Windows: Dokany library (for Dokany VFS provider)
- Linux: FUSE libraries (`libfuse-dev`)

**Atlas (on Linux with Samba integration):**
- Samba AD DC (for LDAP-based impersonation)

## Running Babel Hub

Babel Hub is an ASP.NET Core web application hosting four SignalR hubs and an admin dashboard.

```bash
cd src/Babel/Babel.Hub
dotnet run
```

By default, Babel listens on `http://0.0.0.0:5100` through `5103`.

### Configuration

Edit `appsettings.json` to set:
- Hub ID, federation peers, buffer strategy, demand cache settings
- See [Configuration Reference](configuration.md) for full details

### Run as a Service (Linux)

```bash
# Create systemd unit
cat > /etc/systemd/system/babel-hub.service << 'EOF'
[Unit]
Description=Babel Hub - Abdul Central Broker
After=network.target

[Service]
WorkingDirectory=/opt/abdul/babel-hub
ExecStart=/usr/bin/dotnet Babel.Hub.dll
Restart=always
RestartSec=10
User=abdul
Group=abdul
Environment=ASPNETCORE_ENVIRONMENT=Production

[Install]
WantedBy=multi-user.target
EOF

systemctl daemon-reload
systemctl enable babel-hub
systemctl start babel-hub
```

### Run as a Service (Windows)

```powershell
sc create BabelHub binPath= "C:\Abdul\Babel.Hub\Babel.Hub.exe" start= auto
sc description BabelHub "Abdul Babel Hub - Central Broker"
sc start BabelHub
```

## Running Atlas Service

Atlas is a background service that connects to Babel Hub and exposes local filesystems.

```bash
cd src/Atlas/Atlas.Service
dotnet run
```

### Configuration

Edit `appsettings.json` to configure:
- `Id` — Unique Atlas instance name
- `HubUrl` — Babel Hub URL (e.g., `https://hub-server:5100/hubs/control`)
- `FileSystem.AllowedPaths` — Directories that can be accessed remotely
- `FileSystem.DeniedPaths` — Directories explicitly blocked
- `Transfer.DefaultChunkSize` — Chunk size (default 256 KB)

### Run as Daemon (Linux)

```bash
cat > /etc/systemd/system/atlas.service << 'EOF'
[Unit]
Description=Atlas - Abdul File Client
After=network.target babel-hub.service

[Service]
WorkingDirectory=/opt/abdul/atlas
ExecStart=/usr/bin/dotnet Atlas.Service.dll
Restart=always
RestartSec=10
User=abdul
Group=abdul

[Install]
WantedBy=multi-user.target
EOF

systemctl daemon-reload
systemctl enable atlas
systemctl start atlas
```

### Run as Windows Service

```powershell
sc create Atlas binPath= "C:\Abdul\Atlas\Atlas.Service.exe" start= auto
sc description Atlas "Abdul Atlas - File Client Agent"
sc start Atlas
```

## Running Emin Service

Emin mounts a virtual filesystem on the user's workstation. It requires either Dokany (Windows) or FUSE (Linux).

```bash
cd src/Emin/Emin.Service
dotnet run
```

On Windows, Emin will mount at the configured `DriveLetter` (default: `Z:`). On Linux, it mounts at `MountPoint` (default: `/mnt/abdul`).

### Configuration

Edit `appsettings.json`:
- `DriveLetter` / `MountPoint` — Where to mount the VFS
- `HubUrl` — Babel Hub URL
- `Cache.*` — Caching behavior
- `FileSystem.*` — Read-only mode, max file size, case sensitivity

### Run as Windows Service

```powershell
sc create Emin binPath= "C:\Abdul\Emin\Emin.Service.exe" start= auto
sc description Emin "Abdul Emin - Virtual Filesystem"
sc start Emin
```

### Run as Linux Daemon

```bash
# Ensure fuse group membership
usermod -aG fuse abdul

cat > /etc/systemd/system/emin.service << 'EOF'
[Unit]
Description=Emin - Abdul Virtual Filesystem
After=network.target babel-hub.service

[Service]
WorkingDirectory=/opt/abdul/emin
ExecStart=/usr/bin/dotnet Emin.Service.dll
Restart=always
RestartSec=10
User=abdul
Group=abdul

[Install]
WantedBy=multi-user.target
EOF

systemctl daemon-reload
systemctl enable emin
systemctl start emin
```

## Running Caduceus (GUI Client)

```bash
cd src/Caduceus/Caduceus.App
dotnet run
```

Caduceus is an Avalonia UI application. Connect to the hub URL when prompted.

## Running Dalu (TUI Client)

```bash
cd src/Dalu/Dalu.App
dotnet run
```

Dalu is a terminal UI file manager (Midnight Commander style). Use keyboard shortcuts for navigation (see Help topic `CommandReference`).

## Samba AD DC Integration

When Atlas uses `Impersonation.Mode = "LdapGroupProxy"`:

1. **Set up Samba AD DC** on the same server or a reachable domain controller
2. **Configure** `Impersonation.DefaultPolicy` (e.g., `DomainUserIsAdmin`)
3. Atlas will proxy file operations using the authenticated user's AD group memberships
4. The `PathGuard` pipeline enforces path access controls regardless of impersonation mode

## Wireguard Setup Considerations

For sites using `WireguardDirect` transport mode:

1. **Install Wireguard** on all nodes (hub, file servers, workstations)
2. **Configure tunnel** between Atlas and the Babel Hub (or directly to clients)
3. Set `Capabilities.TransportModes` to include `WireguardDirect`
4. Babel Hub will assign `WireguardDirect` mode when probe shows better throughput via direct tunnel
5. Ensure firewall allows UDP on the Wireguard port (default 51820)

## Security Considerations

- **PathGuard** runs a 6-step validation pipeline on every file access. Always configure `AllowedPaths` explicitly.
- **Babel CORS** in production restricts origins to `10.*` addresses with credentials. Adjust for your network.
- **SignalR** connections should be secured with TLS (HTTPS) in production.
- **AuthMiddleware** runs on all Babel Hub requests — ensure proper authentication is configured.
- **Demand cache** files are stored locally on the Babel Hub server — ensure the cache directory has appropriate permissions.
- **Federation** traffic between hubs should also be TLS-encrypted.
- Consider running Babel Hub behind a reverse proxy (nginx, Caddy) for TLS termination.