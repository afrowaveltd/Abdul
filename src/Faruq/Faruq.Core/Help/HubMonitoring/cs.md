# Monitorování Hubu
<!--type:page-->
<!--tags:monitoring,events,dashboard-->
<!--related:Configuration-->
----

Babel Hub poskytuje monitorování událostí v reálném čase přes SignalR endpoint MonitorHub.

## Připojení k MonitorHub

Připojte se k `/hubs/monitor` a zavolejte `Subscribe` s `EventFilter`:

```json
{
  "Sources": ["TransferOrchestrator", "DemandQueue"],
  "EventTypes": ["TransferInitiated", "DemandRequested"],
  "MinimumLevel": "Info"
}
```

Všechny pole filtru jsou volitelná. Null nebo prázdná pole odpovídají všemu.

## Zdroje událostí a typy

| Zdroj                   | Typy událostí                                    |
|-------------------------|--------------------------------------------------|
| ClientRegistry          | ClientConnected, ClientDisconnected              |
| TransferOrchestrator    | TransferInitiated, TransferResumed, TransferPaused, TransferCancelled |
| DemandQueue             | DemandRequested, DemandAvailable, DemandDelivered, DemandExpired, DemandFailed |
| AtlasWorker             | Starting, Started, Stopping, Stopped, FatalError |

## Možnosti filtru

| Pole          | Typ      | Popis                                |
|---------------|----------|--------------------------------------|
| Sources       | string[] | Filtrujte podle názvů zdrojů událostí |
| EventTypes    | string[] | Filtrujte podle názvů typů událostí   |
| TransferIds   | string[] | Filtrujte podle GUID přenosu         |
| MinimumLevel  | Level?   | Minimální závažnost (Debug, Info, Warning, Error) |
| ClientIds     | string[] | Filtrujte podle ID klienta           |

## Události dashboardu

Události jsou odesílány jako `On{EventType}` s payloadem `MonitorEvent` obsahujícím:
- `EventId` — Unikátní identifikátor události
- `Timestamp` — UTC časové razítko
- `Source` — Komponenta, která událost vygenerovala
- `EventType` — Konkrétní název události
- `Level` — Úroveň závažnosti
- `Payload` — Slovník klíč-hodnota s detaily události

Zavolejte `Unsubscribe` pro zastavení příjmu událostí.