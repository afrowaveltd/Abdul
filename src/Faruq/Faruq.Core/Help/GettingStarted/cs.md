# Začínáme
<!--type:page-->
<!--tags:getting-started,quickstart,setup-->
<!--related:ConnectingToHub,FirstTransfer-->
----

Abdul propojuje vaše souborové servery s vaší pracovní stanicí přes centrální hub.

## První kroky

1. **Spusťte Babel Hub** — Centrální broker, který směruje připojení
2. **Připojte Atlas** — Zaregistrujte souborové servery u hubu
3. **Použijte Caduceus nebo Dalu** — Procházejte a přenášejte soubory

## Požadavky

- .NET 9 runtime
- Síťový přístup k Babel Hub (HTTP/WebSocket)
- Samba AD DC pro autentifikaci (volitelné pro počáteční nastavení)

## Rychlé připojení

Spusťte libovolného klienta a nasměrujte ho na URL hubu. Výchozí je:

```
https://vase-hub-server:5100
```

Systém vás provede autentifikací při prvním připojení.