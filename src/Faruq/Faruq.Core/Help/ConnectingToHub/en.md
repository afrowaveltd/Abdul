# Connecting to the Hub
<!--type:page-->
<!--tags:connection,hub,network-->
<!--related:GettingStarted,FirstTransfer,TooltipConnectionStatus-->
----

Abdul clients connect to Babel Hub via SignalR over WebSocket, with automatic fallback to HTTP long-polling.

## Connection Process

1. Client initiates WebSocket connection to `/hubs/control`
2. Client sends a `ConnectRequest` with its ID, type, and capabilities
3. Hub responds with a `ConnectResponse` containing session ID, assigned transport mode, and negotiated parameters
4. Client may send a `ProbeRequest` to measure RTT and throughput
5. Connection is ready for file operations and transfers

## Transport Modes

- **SignalR (WebSocket)** — Default, lowest latency, full duplex
- **HttpPost** — Fallback for restricted networks
- **WireguardDirect** — Direct peer-to-peer via Wireguard tunnel
- **HttpLongPoll** — Last resort, highest latency

## Proxy Considerations

- SignalR WebSocket requires HTTP/1.1 upgrade support on proxies
- If behind a reverse proxy (nginx, Caddy), ensure WebSocket upgrade headers are forwarded
- Set `Connection: Upgrade` and `Upgrade: websocket` headers
- For nginx: `proxy_set_header Upgrade $http_upgrade;`
- Maximum receive message size is 1 MB by default

## Handshake

The handshake has three phases: **CONNECT**, **CAPABILITY TEST**, and **READY**. See [TransferProtocol](help://TransferProtocol) for the full protocol specification.