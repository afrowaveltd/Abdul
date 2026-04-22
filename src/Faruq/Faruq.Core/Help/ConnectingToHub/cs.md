# Připojení k Hubu
<!--type:page-->
<!--tags:connection,hub,network-->
<!--related:GettingStarted,FirstTransfer,TooltipConnectionStatus-->
----

Klienti Abdul se připojují k Babel Hub přes SignalR přes WebSocket s automatickým fallbackem na HTTP long-polling.

## Proces připojení

1. Klient iniciuje WebSocket připojení na `/hubs/control`
2. Klient odešle `ConnectRequest` se svým ID, typem a schopnostmi
3. Hub odpoví `ConnectResponse` obsahujícím ID relace, přidělený režim transportu a vyjednané parametry
4. Klient může odeslat `ProbeRequest` pro měření RTT a propustnosti
5. Připojení je připraveno pro operace se soubory a přenosy

## Režimy přenosu

- **SignalR (WebSocket)** — Výchozí, nejnižší latence, plný duplex
- **HttpPost** — Fallback pro omezené sítě
- **WireguardDirect** — Přímé peer-to-peer přes Wireguard tunel
- **HttpLongPoll** — Poslední možnost, nejvyšší latence

## Proxy poznámky

- SignalR WebSocket vyžaduje podporu HTTP/1.1 upgrade na proxy
- Pokud používáte reverse proxy (nginx, Caddy), zajistěte forwarding WebSocket hlaviček
- Pro nginx nastavte: `proxy_set_header Upgrade $http_upgrade;`

## Handshake

Handshake má tři fáze: **CONNECT**, **CAPABILITY TEST** a **READY**.