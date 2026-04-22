# Hub Monitoring
<!--type:page-->
<!--tags:monitoring,events,dashboard-->
<!--related:Configuration-->
----

Babel Hub provides real-time event monitoring through the MonitorHub SignalR endpoint.

## Connecting to MonitorHub

Connect to `/hubs/monitor` and call `Subscribe` with an `EventFilter`:

```json
{
  "Sources": ["TransferOrchestrator", "DemandQueue"],
  "EventTypes": ["TransferInitiated", "DemandRequested"],
  "MinimumLevel": "Info"
}
```

All filter fields are optional. Null or empty arrays match everything.

## Event Sources and Types

| Source                  | Event Types                                      |
|-------------------------|--------------------------------------------------|
| ClientRegistry          | ClientConnected, ClientDisconnected              |
| TransferOrchestrator    | TransferInitiated, TransferResumed, TransferPaused, TransferCancelled |
| DemandQueue             | DemandRequested, DemandAvailable, DemandDelivered, DemandExpired, DemandFailed |
| AtlasWorker             | Starting, Started, Stopping, Stopped, FatalError |

## Filter Options

| Field         | Type     | Description                         |
|---------------|----------|-------------------------------------|
| Sources       | string[] | Filter by event source names        |
| EventTypes    | string[] | Filter by event type names          |
| TransferIds   | string[] | Filter by transfer GUID             |
| MinimumLevel  | Level?   | Minimum severity (Debug, Info, Warning, Error) |
| ClientIds     | string[] | Filter by client ID                 |

## Dashboard Events

Events are dispatched as `On{EventType}` with a `MonitorEvent` payload containing:
- `EventId` — Unique event identifier
- `Timestamp` — UTC timestamp
- `Source` — Component that generated the event
- `EventType` — Specific event name
- `Level` — Severity level
- `Payload` — Dictionary of key-value pairs with event details

Call `Unsubscribe` to stop receiving events.