# Getting Started
<!--type:page-->
<!--tags:getting-started,quickstart,setup-->
<!--related:ConnectingToHub,FirstTransfer-->
----

Abdul connects your file servers to your workstation through a central hub.

## First Steps

1. **Start Babel Hub** — The central broker that routes connections
2. **Connect Atlas** — Register your file servers with the hub
3. **Use Caduceus or Dalu** — Browse and transfer files

## Requirements

- .NET 9 runtime
- Network access to Babel Hub (HTTP/WebSocket)
- Samba AD DC for authentication (optional for initial setup)

## Quick Connect

Launch any client and point it to your hub URL. The default is:

```
https://your-hub-server:5100
```

The system will guide you through authentication on first connection.